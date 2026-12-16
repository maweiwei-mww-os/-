using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // A room owns just its own meshes. The ocean, ship and render targets are shared with free sailing.
    internal sealed class TideStage : System.IDisposable
    {
        public readonly struct Part
        {
            public readonly Mesh Mesh;
            public readonly Matrix4x4 Model;
            public readonly Vector4 Valve;
            public Part(Mesh mesh,Matrix4x4 model,Vector4 valve)
            { Mesh=mesh; Model=model; Valve=valve; }
        }
        public readonly List<Part> Parts=new List<Part>(72);
        public Matrix4x4 Hull { get; private set; }
        public readonly TideCamera Camera=new TideCamera();
        public float CrossingTime => 1.6f+route.Length*.49f;
        readonly TideBoard board;
        readonly TideCetacean cetacean;
        readonly Mesh landmarks,arch,doors,aqueduct,jet,marker,petals,border,spinner;
        readonly Mesh[] tiles;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly V[] spots;
        readonly float[] wet,angles,highlight,lifts;
        readonly int[] front;
        readonly Queue<int> flood=new Queue<int>(32);
        readonly V entrance,exit;
        readonly int size;
        float aspect,travel,tween;
        int turning=-1,rotation;
        V[] route;
        static readonly V[] Compass={V.forward,V.right,V.back,V.left};

        public TideStage(int chapter,TideBoard board)
        {
            this.board=board;
            size=board.Size;
            int count=size*size;
            spots=new V[count];
            tiles=new Mesh[count];
            wet=new float[count];
            lifts=new float[count];
            front=new int[count];
            highlight=new float[count];
            angles=new float[count];
            var shapes=new Dictionary<int,Mesh>();
            for(int i=0;i<count;i++)
            {
                spots[i]=new V(i%size-(size-1)*.5f,0,i/size-(size-1)*.5f)*6;
                int mask=board.Mask(i);
                if(mask==0) continue;
                int sigil=Sigil(i);
                int key=mask+(board.Fixed(i)?16:0)+32*sigil;
                if(!shapes.TryGetValue(key,out var shape))
                    shapes[key]=shape=Own(CanalTile.Build(chapter,mask,board.Fixed(i),sigil));
                tiles[i]=shape;
            }
            entrance=spots[0]-V.forward*5.7f;
            exit=spots[count-1]+V.forward*5.7f;
            landmarks=Own(TideArchitecture.Landmarks(chapter,size));
            arch=Own(TideArchitecture.Gateway(chapter));
            doors=Own(TideArchitecture.Doors(chapter));
            aqueduct=Own(TideProps.Aqueduct());
            jet=Own(TideProps.Spill());
            marker=Own(TideProps.Pointer());
            petals=Own(TideProps.Drift(chapter,size));
            border=Own(TideRelics.Border(chapter,size));
            spinner=Own(TideRelics.Spinner(chapter));
            if(chapter==2) cetacean=new TideCetacean(Own);
            Reset();
        }

        int Sigil(int i)
        {
            int partner=board.Partner(i);
            if(partner<0) return board.BridgeGroup(i);
            int family=3;
            for(int k=0;k<Min(i,partner);k++) if(board.Partner(k)>k) family++;
            return family;
        }
        Mesh Own(Mesh m){ owned.Add(m);return m; }
        public void Dispose()
        {
            foreach(var mesh in owned)
                if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
            owned.Clear();
        }
        public void Reset()
        {
            System.Array.Clear(angles,0,angles.Length);
            System.Array.Clear(wet,0,wet.Length);
            turning=-1;
            tween=0;
            for(int i=0;i<lifts.Length;i++) lifts[i]=board.HeightOffset(i);
            travel=0;
            route=null;
            Flood();
        }
        public void Turn(int i,int sign)
        {
            turning=i; rotation=sign;
            if(i>=0)
            {
                angles[i]+=90*sign;
                int partner=board.Partner(i);
                if(partner>=0) angles[partner]-=90*sign;
            }
            tween=0;
            Flood();
        }

        // Stagger the fill from actual neighbours, including forks and closed circuits.
        void Flood()
        {
            flood.Clear();
            for(int i=0;i<front.Length;i++) front[i]=-1;
            if(!board.Wet(0)) return;
            front[0]=0;
            flood.Enqueue(0);
            while(flood.Count>0)
            {
                int i=flood.Dequeue();
                for(int d=0;d<4;d++)
                {
                    if((board.Mask(i)&(1<<d))==0) continue;
                    int col=i%size+(int)Compass[d].x,row=i/size+(int)Compass[d].z;
                    if(col<0 || col>=size || row<0 || row>=size) continue;
                    int j=row*size+col;
                    if(front[j]>=0 || !board.Wet(j) || (board.Mask(j)&(1<<((d+2)%4)))==0) continue;
                    front[j]=wet[j]>.84f?0:front[i]+1;
                    flood.Enqueue(j);
                }
            }
        }

        public void SetRoute(int[] path)
        {
            route=new V[path.Length+2];
            route[0]=entrance;
            for(int i=0;i<path.Length;i++) route[i+1]=spots[path[i]];
            route[route.Length-1]=exit+V.forward*2.55f;
        }
        public void Travel(float t){ travel=t; }
        V Course(float t)
        {
            float station=Clamp01(t)*(route.Length-1);
            int i=Min(route.Length-2,FloorToInt(station));
            float u=station-i;
            V a=route[i],b=route[i+1];
            // A quadratic fillet at each joint keeps the hull inside a one-metre half channel.
            const float cut=.18f;
            if(u<cut && i>0)
            {
                float f=(u+cut)/(2*cut);
                return V.Lerp(V.Lerp(V.Lerp(a,route[i-1],cut),a,f),V.Lerp(a,V.Lerp(a,b,cut),f),f);
            }
            if(u>1-cut && i+2<route.Length)
            {
                float f=(u-1+cut)/(2*cut);
                return V.Lerp(V.Lerp(V.Lerp(b,a,cut),b,f),V.Lerp(b,V.Lerp(b,route[i+2],cut),f),f);
            }
            return V.Lerp(a,b,u);
        }

        public Vector2 ScreenPoint(int tile)
        {
            V q=Quaternion.Inverse(Camera.Look)*(spots[tile]+V.up*(3.05f+lifts[tile])-Camera.Eye);
            return new Vector2(.5f*Screen.width+q.x*Screen.height/Camera.Height,
                .5f*Screen.height-q.y*Screen.height/Camera.Height)/TideOverlay.Scale;
        }

        public int Pick(V mouse)
        {
            if(Screen.width==0 || Screen.height==0 || Camera.Height==0) return -1;
            V ray=Camera.Look*V.forward;
            V origin=Camera.Eye+Camera.Look*new V((mouse.x/Screen.width-.5f)*aspect,mouse.y/Screen.height-.5f,0)*Camera.Height;
            int hit=-1;
            for(int i=0;i<tiles.Length;i++)
            {
                if(!tiles[i]) continue;
                V q=origin+ray*((3.05f+lifts[i]-origin.y)/ray.y)-spots[i];
                if(Abs(q.x)>3 || Abs(q.z)>3) continue;
                if(hit<0 || lifts[i]>lifts[hit]) hit=i;
            }
            return hit;
        }

        void Put(Mesh mesh,V p,Quaternion q,Vector4 state=default)
            => Parts.Add(new Part(mesh,Matrix4x4.TRS(p,q,V.one),state));
        static float Rise(float u,float delay)
            => -18*(1-SmoothStep(0,1,InverseLerp(delay,.74f+delay,u)));

        public void Tick(float dt,float aspect,TideJourney game)
        {
            this.aspect=aspect;
            float t=game.Clock,up=game.Reveal;
            bool playing=game.Phase==TidePhase.Turn;
            V keel=entrance,dir=V.forward;
            if(route!=null)
            {
                keel=Course(travel);
                dir=(Course(travel+.004f)-Course(travel-.004f)).normalized;
            }
            Camera.Frame(dt,aspect,game,travel,keel,entrance);
            var id=Quaternion.identity;
            Parts.Clear();
            Put(border,V.up*Rise(up,0),id);
            int chapter=game.Chapter;
            float radius=6.75f*size+10.4f;
            float altitude=(chapter==0?6.3f:chapter==1?.28f:5.5f);
            V rotor=new V(-.75f,altitude,.4f)+new V(.839f,0,.545f)*(.58f*radius)
                +new V(-.545f,0,.839f)*((-.06f*radius-(altitude-5.7f)*.629f)/.777f);
            if(cetacean!=null)
            {
                // Lower the orbiting planet into the gap under the whale.
                rotor+=new V(-.43f,0,-10.6f);
                cetacean.Draw(Parts,t,1-SmoothStep(0,1,InverseLerp(0,.17f,Camera.Bars)));
            }
            rotor.y+=Rise(up,.06f)+Sin(1.1f*t)*(chapter==1?.07f:.32f);
            Put(spinner,rotor,Quaternion.Euler(0,t*(chapter==0?7:chapter==1?5:11),0));
            Put(landmarks,V.up*Rise(up,0),id);
            float gateRise=Rise(up,.225f);
            Put(arch,exit+V.up*gateRise,id,new Vector4(0,game.Gate*.45f,0,0));
            if(game.Gate<.995f) Put(doors,exit+V.up*(gateRise-game.Gate*9),id);
            float dockRise=Max(-3.2f,Rise(up,.025f));
            Put(aqueduct,entrance+V.up*dockRise,id,new Vector4(1,0,0,0));
            Put(aqueduct,exit+V.up*gateRise,id,new Vector4(wet[wet.Length-1],0,0,0));
            float yaw=-Atan2(dir.z,dir.x)*Rad2Deg;
            Hull=Matrix4x4.TRS(keel+V.up*(3.13f+.035f*Sin(3*t)+dockRise),
                Quaternion.Euler(0,yaw,0)*Quaternion.Euler(3*Sin(2*t),0,1.8f*Cos(2.8f*t)),V.one*.323f);

            tween+=dt;
            float fraction=SmoothStep(0,1,tween/.31f);
            for(int i=0;i<tiles.Length;i++)
            {
                if(!tiles[i]) continue;
                int partner=board.Partner(i),group=board.BridgeGroup(i);
                bool linked=partner>=0 && partner==turning;
                bool moving=(i==turning || linked) && fraction<1;
                float turn=angles[i]-(moving?90*rotation*(linked?-1:1)*(1-fraction):0);
                float lift=moving?.88f*Sin(PI*fraction):0;
                if(game.Helm.Open && (i==game.Helm.Cell || partner==game.Helm.Cell))
                {
                    float amount=SmoothStep(0,1,game.Helm.Age/.14f);
                    lift+=.48f*amount;
                    turn+=game.Helm.Pull*amount*(i==game.Helm.Cell?13:-13);
                }
                lifts[i]=MoveTowards(lifts[i],board.HeightOffset(i),dt*4.75f);
                lift+=lifts[i];
                bool hover=playing && ((game.Selected==i && !board.Fixed(i)) ||
                    (group!=0 && board.BridgeGroup(game.Selected)==group) || (partner>=0 && game.Selected==partner));
                bool hint=playing && (game.Suggested==i || (group!=0 && game.BridgeHint==group));
                highlight[i]=MoveTowards(highlight[i],hint || hover?1:0,dt*7);
                float level=Rise(up,(i/size+i%size)*.22f/(size*2-2));
                float fill=front[i]<0?0:Clamp01((tween-.17f-front[i]*.052f)*6);
                if(wet[i]>.83f && front[i]>=0) fill=1;
                wet[i]=MoveTowards(wet[i],fill,dt*5.5f);
                var point=spots[i]+V.up*(level+lift+.09f*highlight[i]);
                int kind=1+Sigil(i);
                var valve=new Vector4(wet[i],highlight[i],kind,hint?1:0);
                Put(tiles[i],point,Quaternion.Euler(0,turn,0),valve);
                if(hint) Put(marker,point+V.up*(4.85f+.22f*Sin(4*t)),Quaternion.Euler(0,66*t,0));
                if(wet[i]<.43f || moving || level<-.01f) continue;
                int leaks=board.LeakMask(i);
                for(int d=0;d<4;d++)
                    if((leaks&(1<<d))!=0) Put(jet,point+Compass[d]*2.98f,Quaternion.Euler(0,90*d,0),valve);
            }
            if(up>.24f) Put(petals,V.zero,id);
        }
    }
}
