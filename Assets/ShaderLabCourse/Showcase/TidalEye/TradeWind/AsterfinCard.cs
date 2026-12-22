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
        bool cardFoil, cardHide, cardIdle, cardDrag, cardMoved, ringPrint;
        Vector2 cardStart, cardLast, cardAngle, cardTarget;
        float cardZoom, cardScale, cardClock, cardPress, cardHeat;

        bool SelectPrint(bool ring)
        {
            var front=Resources.Load<Texture2D>(ring?"TradeWind/AshenPass":"TradeWind/Asterfin");
            var back=Resources.Load<Texture2D>(ring?"TradeWind/ElderTree":"TradeWind/DeepReverse");
            if(!front || !back || !cardMaterial)return false;
            cardMaterial.SetTexture("_Artwork",front);
            cardMaterial.SetTexture("_Reverse",back);
            cardMaterial.SetFloat("_Relic",ring?1:0);
            ringPrint=ring;
            cardHeat=cardPress=0;
            cardMaterial.SetFloat("_Kindle",0);
            return true;
        }

        bool OpenCard()
        {
            if(cardMaterial)return true;
            var shader=Resources.Load<Shader>("TradeWind/Starfoil");
            if(!shader || !shader.isSupported)return false;
            cardMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            if(!SelectPrint(true))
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
            cardHide=cardDrag=cardMoved=false;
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
            if(Input.GetKeyDown(KeyCode.Tab))SelectPrint(!ringPrint);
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
                    if(!cardMoved && (!ringPrint || cardPress<.28f) && Input.GetMouseButtonUp(0))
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
            cardClock+=dt;
            if(cardIdle)cardTarget=new Vector2(14*Sin(cardClock*.54f-.73f),7*Cos(cardClock*.67f-.9f));
            bool kindle=ringPrint && cardDrag && cardPress>.18f;
            cardHeat=MoveTowards(cardHeat,kindle?1:0,dt*(kindle?1.55f:.74f));
            cardMaterial.SetFloat("_Kindle",SmoothStep(0,1,cardHeat));
            cardAngle=Vector2.Lerp(cardAngle,cardTarget,1-Exp(-dt*(cardDrag?24:9)));
            cardScale=Lerp(cardScale,cardZoom,1-Exp(-dt*12));
            SetCardPose(cardAngle.x,cardAngle.y,cardScale,view.aspect,cardClock,cardFoil,false);
            return true;
        }
    }
}

namespace ShaderLabCourse.Showcase.TradeWind
{
    internal sealed partial class SailingPanel
    {
        internal void CardGuide(bool foil,bool ring)
        {
            if(type==null)Prepare();
            scale=Min(Screen.width/760f,Screen.height/850f);
            alpha=1;
            float x=Screen.width/(2*scale), h=Screen.height/scale;
            string gestures=ring?"按住点燃    拖动旋转    单击翻面    滚轮缩放":"拖动旋转    单击翻面    滚轮缩放";
            Text(x,h-26,gestures+(foil?"    空格去箔":"    空格镭射")+"    Tab 换卡    右键复位    H 隐藏    Esc 返回",
                 15,ring?new Color32(220,205,180,231):new Color32(195,211,227,230));
        }
    }
}
