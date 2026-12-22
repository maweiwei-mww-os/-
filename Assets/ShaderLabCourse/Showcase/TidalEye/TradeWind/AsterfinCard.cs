using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase
{
    public sealed partial class TidalEye
    {
        Material cardMaterial, previousPrint;
        MaterialPropertyBlock previousPrintData;
        AudioSource[] cardSources;
        bool[] previousMutes;
        bool cardFoil, cardHide, cardIdle, cardDrag, cardMoved;
        Vector2 cardStart, cardLast, cardAngle, cardTarget;
        float cardZoom, cardScale, cardClock, cardPress, cardHeat;

        // Index 0 is the separate ocean print. The four middle-earth plates
        // form the screening sequence, numbered like the keyboard shortcuts.
        static readonly string[] PrintNames={"Asterfin","AshenPass","BladePass","StarlightPass","DwarvenPass"};
        static readonly string[] ReverseNames={"DeepReverse","ElderTree","MortalSeal","ElvenSeal","DwarvenSeal"};
        static readonly string[] Vales={null,"EmberVale","WinterVale","MoonVale","HearthVale"};
        int printIndex,nextPrint,turnSign;
        float turnTime,turnStartYaw,turnStartPitch,turnScale,reelClock;
        bool turning,exchanged,screening;
        const float TurnDuration=1.05f;

        bool SelectPrint(int index)
        {
            if(!cardMaterial || index<0 || index>=PrintNames.Length)return false;
            var front=Resources.Load<Texture2D>("TradeWind/"+PrintNames[index]);
            var back=Resources.Load<Texture2D>("TradeWind/"+ReverseNames[index]);
            var landscape=index==0?null:Resources.Load<Texture2D>("TradeWind/"+Vales[index]);
            if(!front || !back || (index>0 && !landscape))return false;
            cardMaterial.SetTexture("_Artwork",front);
            cardMaterial.SetTexture("_Reverse",back);
            cardMaterial.SetTexture("_Landscape",landscape);
            cardMaterial.SetFloat("_Relic",index);
            printIndex=index;
            cardHeat=cardPress=0;
            cardMaterial.SetFloat("_Kindle",0);
            return true;
        }

        void BeginTurn(int destination,int direction)
        {
            if(turning || destination==printIndex)return;
            turning=true;exchanged=false;cardDrag=false;cardMoved=false;
            turnTime=0;turnSign=direction;nextPrint=destination;
            turnStartYaw=DeltaAngle(0,cardAngle.x);
            turnStartPitch=cardAngle.y;
            turnScale=cardScale;
            cardIdle=true;
        }

        void AdvanceTurn(float dt)
        {
            turnTime+=dt;
            float t=Clamp01(turnTime/TurnDuration);
            // Both prints meet exactly edge-on. Change the textures behind
            // the moving gilded edge while the light floods the background.
            if(!exchanged && t>=.5f)
            {
                if(!SelectPrint(nextPrint))Debug.LogWarning("Trade Wind / missing print "+nextPrint);
                exchanged=true;
            }
            float ramp=exchanged?1-t:t;
            float fade=SmoothStep(0,1,ramp*2);
            float departure=turnSign*90;
            if(Abs(turnStartYaw)>90)departure=Sign(turnStartYaw)*90;
            float yaw=exchanged?Lerp(-8,-turnSign*90,4*ramp*ramp):Lerp(turnStartYaw,departure,4*ramp*ramp);
            float pitch=exchanged?Lerp(3,0,fade):Lerp(turnStartPitch,0,fade);
            cardTarget=cardAngle=new Vector2(yaw,pitch);
            cardScale=cardZoom=Lerp(turnScale,1,SmoothStep(0,1,t))-.085f*fade;
            cardMaterial.SetFloat("_Passage",fade);
            if(t>=1){turning=false;reelClock=0;}
        }

        void ProjectReel(float dt)
        {
            reelClock+=dt;
            float t=reelClock;
            float tilt=Sin(t*.83f-.73f);
            float flip=SmoothStep(0,1,(t-4.6f)/1.32f);
            float second=SmoothStep(0,1,(t-10.08f)/1.34f);
            cardAngle=cardTarget=new Vector2(13*tilt+180*(flip+second),6*Cos(t*.72f-.8f));
            cardScale=cardZoom=1+.047f*Sin(t*.47f);
            float pulse=t<5 || printIndex==1?2.7f:8.14f;
            cardHeat=SmoothStep(0,1,(t-pulse+1.42f)/1.29f)*(1-SmoothStep(0,1,(t-pulse-.78f)/1.04f));
            if(t>=12)BeginTurn(printIndex%4+1,1);
        }

        bool OpenCard()
        {
            if(cardMaterial)return true;
            var shader=Resources.Load<Shader>("TradeWind/Starfoil");
            if(!shader || !shader.isSupported)return false;
            cardMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            if(!SelectPrint(1))
            {
                Free(cardMaterial);cardMaterial=null;
                Debug.LogWarning("Trade Wind / missing card print");
                return false;
            }
            canvas=GetComponent<MeshRenderer>();
            quad=GetComponent<MeshFilter>().sharedMesh;
            previousPrint=canvas.sharedMaterial;
            previousPrintData=new MaterialPropertyBlock();
            canvas.GetPropertyBlock(previousPrintData);
            canvas.SetPropertyBlock(null);
            canvas.sharedMaterial=cardMaterial;
            cardSources=GetComponentsInChildren<AudioSource>(true);
            previousMutes=new bool[cardSources.Length];
            for(int i=0;i<cardSources.Length;i++)
            {
                previousMutes[i]=cardSources[i].mute;
                cardSources[i].mute=true;
            }
            cardFoil=cardIdle=true;
            cardHide=cardDrag=cardMoved=screening=turning=false;
            cardClock=0;
            cardZoom=cardScale=1;
            cardAngle=cardTarget=new Vector2(-10,5);
            cardLast=Input.mousePosition;
            SetCardPose(cardAngle.x,cardAngle.y,1,view.aspect,0,true,false);
            return true;
        }

        void CloseCard()
        {
            if(!cardMaterial)return;
            if(canvas)
            {
                canvas.sharedMaterial=previousPrint;
                canvas.SetPropertyBlock(previousPrintData.isEmpty?null:previousPrintData);
            }
            for(int i=0;i<cardSources.Length;i++)
                if(cardSources[i])cardSources[i].mute=previousMutes[i];
            cardSources=null;previousMutes=null;
            previousPrintData=null;previousPrint=null;
            Free(cardMaterial);cardMaterial=null;
        }

        void SetCardPose(float yaw,float pitch,float zoom,float aspect,float t,bool foil,bool postcard)
        {
            // Camera rays and both studio lights are transformed into the card's frame.
            var rotation=Quaternion.AngleAxis(pitch,Vector3.right)*Quaternion.AngleAxis(yaw,Vector3.up);
            cardMaterial.SetMatrix("_ViewToCard",Matrix4x4.Rotate(Quaternion.Inverse(rotation)));
            cardMaterial.SetVector("_CardView",new Vector4(aspect,zoom,t,foil?1:0));
            cardMaterial.SetFloat("_Postcard",postcard?1:0);
        }

        bool UpdateCard(float dt)
        {
            bool toggle=Input.GetKeyDown(KeyCode.F1);
            if(!cardMaterial)return toggle && OpenCard();
            if(toggle || Input.GetKeyDown(KeyCode.Escape)){CloseCard();return true;}
            if(Input.GetKeyDown(KeyCode.H))cardHide=!cardHide;
            bool reelKey=Input.GetKeyDown(KeyCode.R);
            if(turning && reelKey)screening=false;
            if(!turning)
            {
                int index=-1;
                bool prev=Input.GetKeyDown(KeyCode.LeftArrow);
                if(prev || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.RightArrow))
                    index=(printIndex+(prev?4:1))%5;
                for(int i=0;i<5;i++)
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))index=(i+1)%5;
                if(index>=0)
                {
                    screening=false;
                    BeginTurn(index,prev?-1:1);
                }
                else if(reelKey)
                {
                    screening=!screening;
                    cardIdle=true;cardDrag=false;
                    reelClock=0;
                    cardAngle.x=DeltaAngle(0,cardAngle.x);
                    if(screening)
                    {
                        cardFoil=true;
                        if(printIndex!=1)BeginTurn(1,1);
                    }
                }
            }
            cardClock+=dt;
            if(turning)AdvanceTurn(dt);
            else if(screening)ProjectReel(dt);
            else HandlePrint(dt);
            cardMaterial.SetFloat("_Kindle",SmoothStep(0,1,cardHeat));
            SetCardPose(cardAngle.x,cardAngle.y,cardScale,view.aspect,cardClock,cardFoil,false);
            return true;
        }

        void HandlePrint(float dt)
        {
            if(Input.GetKeyDown(KeyCode.Space))
            {
                cardFoil=!cardFoil;
                cardIdle=false;
                cardTarget=cardAngle;
            }
            float scroll=Input.mouseScrollDelta.y;
            cardZoom=Clamp(cardZoom*Pow(1.1f,scroll),.66f,1.95f);
            var p=(Vector2)Input.mousePosition;
            float unit=Max(1,Min(Screen.width,Screen.height));
            if(Input.GetMouseButtonDown(0))
            {
                cardIdle=false;
                cardDrag=true;
                cardMoved=false;
                cardPress=0;
                cardStart=p;
                cardTarget=cardAngle;
            }
            if(cardDrag)
            {
                cardPress+=dt;
                if((p-cardStart).sqrMagnitude>16)cardMoved=true;
                if(cardMoved)
                {
                    cardTarget+=(p-cardLast)*new Vector2(235,-130)/unit;
                    cardTarget.y=Clamp(cardTarget.y,-65,65);
                }
                if(!Input.GetMouseButton(0))
                {
                    if(!cardMoved && (printIndex==0 || cardPress<.28f) && Input.GetMouseButtonUp(0))
                        cardTarget=new Vector2(Round(cardAngle.x/180)*180+180,0);
                    cardDrag=false;
                }
            }
            else if(!Input.GetMouseButton(0) && (p-cardLast).sqrMagnitude>0 && Application.isFocused &&
                    p.x>=0 && p.y>=0 && p.x<Screen.width && p.y<Screen.height)
            {
                cardIdle=false;
                var offset=(p-new Vector2(Screen.width,Screen.height)*.5f)/unit;
                cardTarget=new Vector2(Round(cardTarget.x/180)*180+Clamp(offset.x*47,-24,24),Clamp(-offset.y*38,-19,19));
            }
            cardLast=p;
            if(Input.GetMouseButtonDown(1))
            {
                cardIdle=true;cardDrag=false;cardZoom=1;cardClock=0;
                cardAngle.x=DeltaAngle(0,cardAngle.x);
            }
            if(cardIdle)cardTarget=new Vector2(14*Sin(cardClock*.54f-.73f),7*Cos(cardClock*.67f-.9f));
            bool kindle=printIndex>0 && cardDrag && cardPress>.18f;
            bool seal=printIndex>=2 && Cos(cardAngle.x*Deg2Rad)>0;
            float rate=seal?(printIndex==3?.95f:.62f):1.55f;
            cardHeat=MoveTowards(cardHeat,kindle?1:0,dt*(kindle?rate:.74f));
            cardAngle=Vector2.Lerp(cardAngle,cardTarget,1-Exp(-dt*(cardDrag?24:9)));
            cardScale=Lerp(cardScale,cardZoom,1-Exp(-dt*12));
        }
    }
}

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        static readonly string[] DeckNames={"星鲸    ·    特别篇","至尊魔戒    ·    收藏","人类    ·    九戒","精灵    ·    三戒","矮人    ·    七戒"};
        internal void CardGuide(int index)
        {
            if(type==null)Prepare();
            scale=Min(Screen.width/755f,Screen.height/860f);
            alpha=1;
            float x=Screen.width/(2*scale), h=Screen.height/scale;
            Text(x,26,DeckNames[index],18,new Color32(252,228,181,248),title);
            Text(x,h-26,"←  →  换卡      单击翻面      按住唤醒      拖动旋转      滚轮缩放      R 巡展      H 隐藏      Esc 返回",
                 15,new Color32(231,226,212,241));
        }
    }
}
