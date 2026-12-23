using System;

// Edge measurements of the outsole in 2% increments, toes at the left.
// Coordinates are from the product photographs identified in Tools/KobeStudio/README.md.
// Occluded edge samples were interpolated across the arch to exclude the floor shadow.
namespace KobeStudio
{
    internal sealed class Planform
    {
        public readonly int Toe, Span, Mid;
        readonly int[] outer, inner;
        public Planform(int id)
        {
            switch(id)
            {
                case 4:
                    Toe=132; Span=1175; Mid=938;
                    outer=new[] {
                        880,830,801,780,763,750,738,729,720,712,703,695,689,683,678,674,670,
                        667,667,668,670,674,681,690,705,708,712,716,721,725,728,729,730,731,
                        732,733,735,739,743,749,754,762,772,782,792,800,811,822,841,866,908 };
                    inner=new[] {
                        948,998,1028,1047,1060,1069,1075,1084,1086,1090,1092,1095,1100,1100,1103,1102,1103,
                        1103,1101,1099,1091,1085,1074,1064,1056,1051,1048,1044,1040,1039,1039,1041,1045,1049,
                        1055,1061,1069,1077,1086,1092,1099,1103,1104,1104,1100,1096,1088,1074,1056,1027,983 };
                    break;
                case 5:
                    Toe=99; Span=880; Mid=703;
                    outer=new[] {
                        686,634,609,592,580,565,556,549,541,534,524,519,514,509,505,502,501,
                        500,498,499,503,505,515,522,524,531,536,546,557,568,574,577,579,579,
                        580,580,578,577,577,577,576,576,576,576,578,582,590,598,610,632,671 };
                    inner=new[] {
                        709,756,772,791,801,809,814,820,824,829,829,829,830,830,830,829,826,
                        822,816,810,803,798,795,793,791,790,790,791,791,791,792,792,793,794,
                        796,798,803,814,816,831,826,827,830,828,828,827,822,806,791,768,732 };
                    break;
                case 6:
                    Toe=132; Span=1175; Mid=925;
                    outer=new[] {
                        880,829,801,780,764,750,737,726,716,707,698,691,682,675,669,664,660,
                        658,659,660,663,666,673,680,696,701,707,713,717,719,723,725,730,732,
                        734,735,736,737,741,745,747,746,748,753,759,768,780,796,818,849,901 };
                    inner=new[] {
                        960,1006,1033,1050,1063,1073,1082,1089,1093,1097,1100,1102,1103,1104,1104,1103,1103,
                        1101,1098,1094,1087,1079,1074,1069,1064,1063,1065,1064,1063,1064,1064,1065,1064,1062,
                        1065,1067,1070,1073,1082,1091,1098,1101,1102,1102,1101,1096,1088,1075,1055,1029,984 };
                    break;
                default: throw new ArgumentOutOfRangeException("id");
            }
        }
        static float Edge(int[] a,float x)
        {
            float k=Math.Min(50f,Math.Max(0f,x*50));
            int j=Math.Min(49,(int)k);
            float f=k-j;
            float m=.5f*(a[j+1]-a[Math.Max(j-1,0)]), n=.5f*(a[Math.Min(50,j+2)]-a[j]);
            return a[j]+(a[j+1]-a[j])*f*f*(3-2*f)+f*(1-f)*(m*(1-f)-n*f);
        }
        public float Center(float x)
        {
            return (.5f*(Edge(outer,x)+Edge(inner,x))-Mid)/Span;
        }
        public float Width(float x)
        {
            if(x<=0||x>=1) return 0;
            if(x<.02f) return Width(.02f)*(float)Math.Sqrt(x/.02f);
            if(x>.98f) return Width(.98f)*(float)Math.Sqrt((1-x)/.02f);
            return .5f*(Edge(inner,x)-Edge(outer,x))/Span;
        }
    }
}
