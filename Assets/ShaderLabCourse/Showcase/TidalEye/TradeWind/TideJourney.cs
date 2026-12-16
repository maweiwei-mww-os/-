using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed class TideChapter
    {
        public readonly string Id, Name, Line;
        public readonly int Beacon;
        TideChapter(string id, string name, string line, int beacon)
        {
            Id=id; Name=name; Line=line; Beacon=beacon;
        }
        public static readonly TideChapter[] All={
            new TideChapter("sundial","日轮悬庭","把第一缕海水引向日轮之门",0),
            new TideChapter("garden","暮金水苑","让每一座支池都盛满潮水",2),
            new TideChapter("orrery","星轨天穹","闭合最后的环流，点亮星轨",4)
        };
    }

    // A zero means an unopened seal. Only persist best scores, not scene objects or transient animations.
    internal sealed class TideLog
    {
        const string Prefix="ShaderLabCourse.TradeWind.Tides.v1.";
        readonly int[] best=new int[TideChapter.All.Length];
        readonly bool save;
        static string Key(int chapter) => Prefix+TideChapter.All[chapter].Id;
        public int Best(int chapter) => best[chapter];
        public int Cleared { get; private set; }
        public int Current => Min(Cleared,best.Length-1);

        public TideLog(bool persistent)
        {
            save=persistent;
            if(!save) return;
            for(int i=0;i<best.Length;i++)
            {
                int value=PlayerPrefs.GetInt(Key(i),0);
                if(value<=0) break;
                best[i]=value;
                Cleared++;
            }
        }
        public void Record(int chapter,int moves)
        {
            if(chapter>Cleared || moves<=0 || (best[chapter]>0 && best[chapter]<=moves)) return;
            best[chapter]=moves;
            if(chapter==Cleared) Cleared++;
            if(!save) return;
            PlayerPrefs.SetInt(Key(chapter),moves);
            PlayerPrefs.Save();
        }
    }

    internal enum TidePhase { Sea, Curtain, Rise, Turn, Crossing, Clear }
    internal enum TideAction
    {
        None, Back, Undo, Hint, Reset, Next, Replay, Skip, Flood, Ebb, Sound, Map, Camera,
        Enter, Resume, Chapter1, Chapter2, Chapter3, Rescue, Weather, Ping, Leave, Again, Land, Count
    }

    // The sea keeps its own simulation clock. No ship physics or drive input runs inside a sanctuary.
    internal sealed class TideJourney : System.IDisposable
    {
        public readonly TideLog Log;
        public readonly CliffRun Trail=new CliffRun();
        public readonly TideHelm Helm=new TideHelm();
        public TidePhase Phase { get; private set; }
        public TideBoard Board { get; private set; }
        public TideStage Stage { get; private set; }
        public int Chapter { get; private set; }
        public float Clock { get; private set; }
        public float Age { get; private set; }=100;
        public int Selected { get; private set; }
        public int Suggested { get; private set; }=-1;
        public int BridgeHint { get; private set; }
        public float MessageTime { get; private set; }
        public string Message { get; private set; }
        public int Hints { get; private set; }
        public bool InRoom => Stage!=null;
        public bool Active => Phase!=TidePhase.Sea;
        public bool Last => Chapter==TideChapter.All.Length-1;
        public bool Practice { get; private set; }
        public bool NewRecord { get; private set; }
        public float Gate { get; private set; }
        public float Reveal => Phase==TidePhase.Rise?Clamp01(Age/4.25f):1;
        float opened=1;
        public float Curtain => Phase==TidePhase.Curtain?SmoothStep(0,1,Age/.68f):1-SmoothStep(0,1,opened);
        public int Beacon => Log.Cleared<TideChapter.All.Length?TideChapter.All[Log.Current].Beacon:-1;
        int nextChapter, ignoreBeacon=-1;
        bool keyboard;
        Vector3 mouse;
        float rotateWait;

        public bool Linked {get;set;}
        public int PassageTo {get;private set;}=-1;
        public TideJourney(bool persistent) { Log=new TideLog(persistent); }
        public void Landfall(int chapter)
        {
            if(Active || chapter<0 || chapter>Log.Current)return;
            Practice=false;
            ChangeRoom(chapter);
        }
        // Sea gates are now owned by StarPassage. Keep the old stamp checks
        // for the archival film controller and keep direct replay shortcuts.
        public void CheckSea(Voyage voyage,TideAction action)
        {
            if(Active)return;
            int target=Beacon;
            if(ignoreBeacon>=0 && Vector2.Distance(voyage.Position,(Vector2)voyage.Stamps[ignoreBeacon])>12)
                ignoreBeacon=-1;
            int chosen=-1;
            for(int i=0;i<TideChapter.All.Length;i++)
                if(Input.GetKeyDown(KeyCode.Alpha1+i) && i<=Log.Current) chosen=i;
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || action==TideAction.Enter) chosen=Log.Current;
            int index=action-TideAction.Chapter1;
            if(index>=0 && index<=Log.Current) chosen=index;
            // A rehearsal starts at the current chapter and never writes to the log.
            bool rehearsal=false;
            for(int i=0;i<TideChapter.All.Length;i++)
                if(Input.GetKeyDown(KeyCode.F6+i)){ chosen=i; rehearsal=true; }
            if(chosen<0 && !voyage.Rescue.Resident && target>=0 && target!=ignoreBeacon &&
               Vector2.Distance(voyage.Position,(Vector2)voyage.Stamps[target])<7) chosen=Log.Current;
            if(chosen<0) return;
            if(target>=0) ignoreBeacon=target;
            if(!voyage.Rescue.Resident)voyage.Anchor();
            if(rehearsal)Preview(chosen);
            else { Practice=false; ChangeRoom(chosen); }
        }

        internal void Preview(int chapter)
        {
            if(Active || chapter<0 || chapter>=TideChapter.All.Length)return;
            Practice=true;
            ChangeRoom(chapter);
        }

        void Set(TidePhase phase) { Phase=phase; Age=0; }
        void ChangeRoom(int id)
        {
            if(id>=0)PassageTo=-1;
            Helm.Cancel();
            nextChapter=id;
            Set(TidePhase.Curtain);
        }
        void RevealRoom()
        {
            opened=0;
            Dispose();
            if(nextChapter<0) { Set(TidePhase.Sea); return; }
            Chapter=nextChapter;
            Board=new TideBoard(Chapter);
            Stage=new TideStage(Chapter,Board);
            Selected=Suggested=-1;
            Hints=BridgeHint=0;
            Gate=rotateWait=MessageTime=0;
            NewRecord=keyboard=false;
            mouse=Input.mousePosition;
            Set(TidePhase.Rise);
        }
        public void Dispose()
        {
            Stage?.Dispose();
            Stage=null; Board=null;
        }

        void Say(string text,float seconds=2)
        {
            Message=text;
            MessageTime=seconds;
        }
        void Changed()
        {
            rotateWait=Board.LastBridge==0?.32f:.52f;
            Suggested=-1;
            BridgeHint=0;
            MessageTime=0;
            Stage.Turn(Board.LastCell,Board.LastTurn);
            if(Board.Solved)
            {
                Stage.SetRoute(Board.Route());
                Set(TidePhase.Crossing);
            }
        }
        void Finish()
        {
            Gate=1;
            Stage.Travel(1);
            int best=Log.Best(Chapter);
            NewRecord=!Practice && (best==0 || Board.Moves<best);
            if(!Practice)
            {
                Log.Record(Chapter,Board.Moves);
                if(Linked)PassageTo=Chapter+1;
            }
            Set(TidePhase.Clear);
        }

        public void Update(float dt,float aspect,TideAction action)
        {
            Clock+=dt; Age+=dt;
            opened=Min(1,opened+dt/.76f);
            MessageTime=Max(0,MessageTime-dt);
            rotateWait=Max(0,rotateWait-dt);
            if(Phase==TidePhase.Sea) return;
            if(Phase==TidePhase.Curtain)
            {
                if(Age>=.68f)
                {
                    RevealRoom();
                    Stage?.Tick(0,aspect,this);
                }
                return;
            }
            bool enter=Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            bool click=Input.GetMouseButtonDown(0);
            if(Helm.Held && Input.GetKeyDown(KeyCode.Escape)) { Helm.Cancel();return; }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B) || action==TideAction.Back)
            {
                if(Phase==TidePhase.Crossing) Finish();
                ChangeRoom(-1);
                return;
            }
            if(Phase==TidePhase.Rise)
            {
                if(Age>4.47f || enter || action==TideAction.Skip) Set(TidePhase.Turn);
            }
            else if(Phase==TidePhase.Turn) PlayTurn(action,enter,click);
            else if(Phase==TidePhase.Crossing)
            {
                Gate=SmoothStep(0,1,InverseLerp(.62f,1.94f,Age));
                float travel=Clamp01((Age-1.58f)/Stage.CrossingTime);
                Stage.Travel(travel);
                if(travel>=1 || enter || action==TideAction.Skip) Finish();
            }
            else if(Phase==TidePhase.Clear)
            {
                if(PassageTo>=0 && Age>=3.4f)ChangeRoom(-1);
                else if(enter || action==TideAction.Next) ChangeRoom(Last || PassageTo>=0?-1:Chapter+1);
                else if(Input.GetKeyDown(KeyCode.R) || action==TideAction.Replay) ChangeRoom(Chapter);
            }
            Stage.Tick(dt,aspect,this);
        }

        void PlayTurn(TideAction action,bool enter,bool click)
        {
            if(Helm.Held) { Steer();return; }
            if(Input.mousePosition!=mouse || click || Input.GetMouseButtonDown(1))
            {
                keyboard=false;
                mouse=Input.mousePosition;
            }
            int pick=TideOverlay.RoomHit(Phase,Chapter)==TideAction.None?Stage.Pick(Input.mousePosition):-1;
            if(!keyboard) Selected=pick;
            int stride=Input.GetKeyDown(KeyCode.UpArrow)?Board.Size:
                Input.GetKeyDown(KeyCode.DownArrow)?-Board.Size:
                Input.GetKeyDown(KeyCode.RightArrow)?1:Input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
            if(stride!=0)
            {
                keyboard=true;
                if(Selected<0) Selected=Board.Hint();
                else
                {
                    int n=Board.Size*Board.Size;
                    for(int i=0;i<n;i++)
                    {
                        Selected=(Selected+stride+n)%n;
                        if(Board.Mask(Selected)!=0) break;
                    }
                }
            }

            if(rotateWait>0 || action==TideAction.Sound) return;
            int bridge=action==TideAction.Flood || Input.GetKeyDown(KeyCode.Alpha1)?1:
                action==TideAction.Ebb || Input.GetKeyDown(KeyCode.Alpha2)?2:0;
            if(bridge>0 && Board.ToggleBridge(bridge)) { Changed(); return; }
            if(action==TideAction.Hint || Input.GetKeyDown(KeyCode.H))
            {
                BridgeHint=Board.HintBridge();
                if(BridgeHint!=0)
                {
                    Hints++;
                    Suggested=Selected=-1;
                    Say(BridgeHint==1?"按 1 升起青桥，与水面持平":"按 2 降下红桥，与水面持平",4);
                    return;
                }
                Suggested=Selected=Board.Hint();
                if(Suggested<0) return;
                keyboard=true;
                Hints++;
                Say(Board.HintTurn(Suggested)>0?"让金光标出的水渠顺时针旋转一次":"让金光标出的水渠逆时针旋转一次",4);
                return;
            }
            if(action==TideAction.Reset || Input.GetKeyDown(KeyCode.R))
            {
                Board.Reset(); Stage.Reset();
                BridgeHint=0;
                Selected=Suggested=-1;
                Say("水渠已复位");
                return;
            }
            if(action==TideAction.Undo || Input.GetKeyDown(KeyCode.Z))
            {
                if(Board.Undo()) Changed(); else Say("当前已经是初始布局");
                return;
            }
            bool keyHelm=Input.GetKeyDown(KeyCode.G);
            if((click || keyHelm) && action==TideAction.None && Selected>=0 && !Board.Fixed(Selected) &&
               Board.BridgeGroup(Selected)==0 && TideOverlay.Scale>0)
            {
                Helm.Start(Selected,keyHelm?Stage.ScreenPoint(Selected):TideOverlay.Pointer(TideOverlay.Scale),keyHelm);
                // Do not feed the opening G key into confirmation on the same frame.
                if(!keyHelm) Steer();
                return;
            }
            int turn=Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q)?-1:
                click || enter || Input.GetKeyDown(KeyCode.E)?1:0;
            if(turn==0 || action!=TideAction.None) return;
            if(Selected<0 && enter) {Selected=Board.Hint();keyboard=true;return;}
            if(Selected<0) return;
            int group=Board.BridgeGroup(Selected);
            if(group!=0 && Board.ToggleBridge(group)) { Changed(); return; }
            if(Board.Fixed(Selected)) { Say("金锁固定了石台，试试带弧形箭头的水渠"); return; }
            if(Board.Rotate(Selected,turn)) Changed();
        }

        void Steer()
        {
            int cell=Helm.Cell,turn=Helm.Read(Board);
            if(turn!=0 && Board.Rotate(cell,turn)) Changed();
        }
    }
}
