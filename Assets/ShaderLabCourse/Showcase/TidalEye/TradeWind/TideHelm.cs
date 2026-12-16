using UnityEngine;
using static UnityEngine.Mathf;

namespace ShaderLabCourse.Showcase.TradeWind
{
    // Capture the tile on press. A short click is still a single clockwise turn.
    // A hold or a sideways drag opens the wheel. Returning to its hub cancels.
    internal sealed class TideHelm
    {
        public int Cell { get; private set; }=-1;
        public bool Held => Cell>=0;
        public bool Open { get; private set; }
        public bool Keyboard { get; private set; }
        public Vector2 Center { get; private set; }
        public float Pull { get; private set; }
        public float Age => Time.unscaledTime-opened;
        public int Direction { get; private set; }
        public int Wet { get; private set; }
        public int Leaks { get; private set; }
        float pressed,opened;
        Vector2 origin;

        public void Start(int cell,Vector2 point,bool keyboard)
        {
            Cell=cell;
            Keyboard=keyboard;
            pressed=opened=Time.unscaledTime;
            origin=point;
            Center=point;
            Pull=Direction=0;
            Open=keyboard;
        }
        public void Cancel()
        {
            Cell=-1;
            Open=false;
            Keyboard=false;
            Direction=0;
            Pull=0;
        }
        // Return only a committed quarter-turn. Losing focus can never commit a move.
        public int Read(TideBoard board)
        {
            float s=TideOverlay.Scale;
            if(!Application.isFocused || s<=0 || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {Cancel();return 0;}
            float width=Screen.width/s,height=Screen.height/s;
            Vector2 p=TideOverlay.Pointer(s);
            Center=new Vector2(Clamp(origin.x,176,width-176),Clamp(origin.y,170,height-170));
            float dx=p.x-origin.x;
            if(!Open && (Time.unscaledTime-pressed>.23f || Abs(dx)>16))
            {
                Open=true;
                opened=Time.unscaledTime;
            }
            if(Keyboard)
            {
                if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q)) Pull=-1;
                if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.E)) Pull=1;
                if(Input.GetMouseButtonDown(0)) Pull=Clamp((p.x-Center.x)/88,-1,1);
                if(Input.GetKeyDown(KeyCode.DownArrow)) Pull=0;
            }
            else Pull=Clamp(dx/88,-1,1);
            int next=Abs(Pull)<.32f?0:Pull>0?1:-1;
            if(next!=Direction)
            {
                Direction=next;
                board.Forecast(Cell,Direction,out int wet,out int leaks);
                Wet=wet;
                Leaks=leaks;
            }
            bool confirm=Keyboard?Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ||
                Input.GetKeyDown(KeyCode.G) || Input.GetMouseButtonDown(0):Input.GetMouseButtonUp(0);
            if(!confirm)
            {
                if(!Keyboard && !Input.GetMouseButton(0)) Cancel();
                return 0;
            }
            int result=Open?Direction:1;
            if(!Keyboard && (p.x<0 || p.y<0 || p.x>width || p.y>height)) result=0;
            Cancel();
            return result;
        }
    }
}
