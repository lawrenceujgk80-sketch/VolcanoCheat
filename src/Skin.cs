using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace VPCheat
{
    public partial class Plugin
    {
        private readonly Dictionary<long,GUIStyle> _tiles=new Dictionary<long,GUIStyle>();
        private readonly Dictionary<int,GUIStyle> _typeStyles=new Dictionary<int,GUIStyle>();
        private readonly Dictionary<int,Texture2D> _icons=new Dictionary<int,Texture2D>();
        private GUIStyle _input;
        private int _lastWidth, _lastHeight;
        private float _zoom=1f;
        private Color Dye(int rgb)
        {
            return new Color((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1f);
        }
        private bool Paint { get { return Event.current.type==EventType.Repaint; } }
        private GUIStyle Face(int size,bool bold,int align=0,bool wrap=false)
        {
            int index=size*16+align+(bold?4:0)+(wrap?8:0);
            GUIStyle g;
            if (_typeStyles.TryGetValue(index,out g)) return g;
            g=new GUIStyle();
            g.font=font;
            g.fontSize=size;
            g.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            g.alignment=align==1 ? TextAnchor.MiddleCenter : align==2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            g.wordWrap=wrap;
            g.clipping=TextClipping.Clip;
            _typeStyles[index]=g;
            return g;
        }
        private int WidthOf(string value,int size)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            return (int)Math.Ceiling(Face(size,false).CalcSize(new GUIContent(value)).x);
        }
        private void Txt(int x,int y,int w,int h,string s,int size,int color,int align=0,bool bold=false,bool wrap=false)
        {
            if(!Paint || string.IsNullOrEmpty(s)) return;
            GUIContent c=new GUIContent(s);
            GUIStyle g=Face(size,bold,align,wrap);
            while(size>11 && (wrap ? g.CalcHeight(c,w)>h : g.CalcSize(c).x>w)) g=Face(--size,bold,align,wrap);
            g.normal.textColor=Dye(color);
            g.Draw(new Rect(x,y,w,h),c,false,false,false,false);
        }
        private void Tile(int x,int y,int w,int h,int color,int edge=0)
        {
            if(!Paint || w<1 || h<1) return;
            if(w<14 || h<14)
            {
                Color old=GUI.color;
                GUI.color=Dye(color);
                GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
                GUI.color=old;
                return;
            }
            long key=((long)color<<24)+(long)edge;
            GUIStyle g;
            if(!_tiles.TryGetValue(key,out g))
            {
                Texture2D tex=new Texture2D(16,16,TextureFormat.RGBA32,false);
                tex.hideFlags=HideFlags.HideAndDontSave;
                tex.wrapMode=TextureWrapMode.Clamp;
                for(int j=0;j<16;j++) for(int i=0;i<16;i++)
                {
                    float dx=Math.Max(0,Math.Abs(i-7.5f)-2),dy=Math.Max(0,Math.Abs(j-7.5f)-2);
                    float d=6f-(float)Math.Sqrt(dx*dx+dy*dy);
                    Color tone=Dye(color);
                    if(edge!=0) tone=Color.Lerp(Dye(edge),tone,Mathf.Clamp01(d-0.5f));
                    tone.a=Mathf.Clamp01(d+0.5f);
                    tex.SetPixel(i,j,tone);
                }
                tex.Apply(false,true);
                g=new GUIStyle(); g.normal.background=tex; g.border=new RectOffset(7,7,7,7);
                _tiles[key]=g;
            }
            g.Draw(new Rect(x,y,w,h),GUIContent.none,false,false,false,false);
        }
        private void Glyph(int x,int y,int size,int index,int color)
        {
            if(!Paint) return;
            Texture2D icon;
            if(!_icons.TryGetValue(index,out icon))
            {
                icon=new Texture2D(48,48,TextureFormat.RGBA32,true);
                icon.hideFlags=HideFlags.HideAndDontSave;
                icon.wrapMode=TextureWrapMode.Clamp;
                float[] alpha=new float[48*48];
                foreach(string line in Symbols[index].Split('|'))
                {
                    string[] p=line.Split(' ');
                    for(int n=2;n<p.Length;n+=2)
                    {
                        float ax=int.Parse(p[n-2])*2,ay=int.Parse(p[n-1])*2;
                        float dx=int.Parse(p[n])*2-ax,dy=int.Parse(p[n+1])*2-ay;
                        for(int j=0;j<48;j++) for(int i=0;i<48;i++)
                        {
                            float u=i+0.5f-ax,v=j+0.5f-ay,t=Mathf.Clamp01((u*dx+v*dy)/(dx*dx+dy*dy));
                            u-=t*dx; v-=t*dy;
                            int at=j*48+i;
                            alpha[at]=Math.Max(alpha[at],Mathf.Clamp01(2.45f-(float)Math.Sqrt(u*u+v*v)));
                        }
                    }
                }
                for(int j=0;j<48;j++) for(int i=0;i<48;i++) icon.SetPixel(i,47-j,new Color(1,1,1,alpha[j*48+i]));
                icon.Apply(true,true); _icons[index]=icon;
            }
            Color old=GUI.color;
            GUI.color=Dye(color);
            GUI.DrawTexture(new Rect(x,y,size,size),icon);
            GUI.color=old;
        }
        private bool Hover(int x,int y,int w,int h)
        {
            return new Rect(x,y,w,h).Contains(Event.current.mousePosition);
        }
        private bool Hit(int x,int y,int w,int h,bool enabled)
        {
            Rect r=new Rect(x,y,w,h);
            if (Event.current.type==EventType.MouseDown && Event.current.button==0 && r.Contains(Event.current.mousePosition))
                GUIUtility.keyboardControl=0;
            bool active=GUI.enabled;
            GUI.enabled=active && enabled;
            bool result=GUI.Button(r,GUIContent.none,GUIStyle.none);
            GUI.enabled=active;
            return result && enabled;
        }
        private bool Focused(string id) { return GUI.GetNameOfFocusedControl()=="VP."+id; }
        private string Field(int x,int y,int w,int h,string value,string id)
        {
            GUI.SetNextControlName("VP."+id);
            return GUI.TextField(new Rect(x,y,w,h),value ?? "",id.StartsWith("query",StringComparison.Ordinal)?80:24,_input);
        }
        private void DragTitle() { GUI.DragWindow(new Rect(0,0,577,58)); }
        private Font font;
        private Rect rect;
        private void OnGUI()
        {
            if(!show) return;
            if(_input==null)
            {
                try { font=Font.CreateDynamicFontFromOSFont(new string[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},15); }
                catch(Exception) { font=null; }
                _input=new GUIStyle(Face(14,false));
                _input.padding=new RectOffset(5,5,0,0);
                _input.normal.textColor=_input.focused.textColor=_input.hover.textColor=_input.active.textColor=Dye(Text);
            }
            int sw=Screen.width, sh=Screen.height;
            if(sw<1 || sh<1) return;
            if(sw!=_lastWidth || sh!=_lastHeight)
            {
                _lastWidth=sw; _lastHeight=sh;
                _zoom=Math.Max(.1f,Math.Min(1.35f,Math.Min((sw-20f)/W,Math.Min((sh-20f)/H,uiScale))));
                rect=new Rect(16f,Math.Max(8f,Math.Min(28f,(sh/_zoom-H)/2)),W,H);
            }
            rect.x=Mathf.Clamp(rect.x,0f,Mathf.Max(0,sw/_zoom-W));
            rect.y=Mathf.Clamp(rect.y,0f,Mathf.Max(0,sh/_zoom-H));
            Matrix4x4 before=GUI.matrix;
            Color color=GUI.color, background=GUI.backgroundColor, content=GUI.contentColor;
            try
            {
                GUI.matrix=Matrix4x4.Scale(new Vector3(_zoom,_zoom,1f));
                GUI.color=GUI.backgroundColor=GUI.contentColor=Color.white;
                rect=GUI.Window(0x56504331,rect,DrawWindow,GUIContent.none,GUIStyle.none);
            }
            catch(ExitGUIException) { throw; }
            catch(Exception e) { Error(e); }
            finally
            {
                GUI.matrix=before;
                GUI.color=color; GUI.backgroundColor=background; GUI.contentColor=content;
            }
        }

        const int W=828,H=724;
        const int Paper=0xFAF0DE,Card=0xFFFBF1,Rim=0xE1CDAF,Text=0x4A3029,Muted=0x816452,
            Gold=0xB84C2F,Sea=0x286449,Rose=0xA03621,Base=0xFFF6E4,Well=0xFFFFFF,Dark=0x683427;
        const int Plain=0,Pick=1,Go=2,Risk=3,Quiet=4,Marked=5,Tab=6,SelectedTab=7;
        string _hint;

        private readonly string[] Symbols = {
            "2 20 9 9 15 9 22 20 2 20|7 13 10 15 12 12 14 15 17 13|9 6 8 3|12 5 13 2|16 6 18 4",
            "3 8 12 3 21 8 21 18 12 22 3 18 3 8 12 12 21 8|12 12 12 22|8 6 17 10 17 14",
            "12 21 3 12 2 8 4 5 8 4 12 7 16 4 20 5 22 8 21 12 12 21",
            "4 7 20 7|4 17 20 17|9 4 9 10|15 14 15 20",
            "4 3 20 3 20 21 4 21 4 3|8 3 8 11 11 9 14 11 14 3|9 16 15 16",
            "12 3 16 5 18 9 16 13 12 15 8 13 6 9 8 5 12 3|9 14 6 22 12 19 18 22 15 14",
            "2 6 7 11 12 3 17 11 22 6 19 17 5 17 2 6|6 20 18 20|12 11 12 13",
            "4 12 10 18 20 6", "10 3 15 5 17 10 15 15 10 17 5 15 3 10 5 5 10 3|15 15 21 21",
            "6 6 18 18|6 18 18 6", "15 5 8 12 15 19", "9 5 16 12 9 19",
            "12 1 22 12 12 23 2 12 12 1|12 7 16 12 12 17 8 12 12 7",
            "2 4 22 4 22 20 2 20 2 4|6 9 7 9|11 9 12 9|16 9 17 9|8 15 16 15",
            "12 2 21 12 12 22 3 12 12 2",
            "0 20 6 16 9 18 16 12 19 15 24 10|1 9 3 10 5 9|7 6 9 7 11 6|6 21 13 18 16 19 24 15",
            "0 10 4 6 11 6 19 16 24 14|0 15 5 11 7 12 10 10 19 18 24 17|0 21 6 19 10 20 16 19 24 21|5 3 4 1|8 3 9 1",
            "0 14 3 12 9 17 13 15 19 20|0 17 5 16 11 20 15 21|0 21 7 22|6 10 6 8 8 6 11 6 13 8 13 11 11 13"
        };
        private void Tip(string text) { if (!string.IsNullOrEmpty(text)) _hint = text; }
        private bool Btn(int x,int y,int w,int h,string label,int kind=Plain,bool enabled=true,int icon=-1,string hint=null)
        {
            bool over = Hover(x,y,w,h);
            if (over && pending==null) Tip(hint);
            int fg = Text, bg = Base, line = Rim;
            switch(kind)
            {
                case Pick: bg=0xE0EFE5; line=0x97BEA7; fg=Sea; break;
                case Go: bg=Gold; line=0xA1442C; fg=0xFFFDF2; break;
                case Risk: bg=0xFCE7DA; line=0xE7B196; fg=Rose; break;
                case Quiet: bg=0; line=0; fg=Muted; break;
                case Marked: bg=0xFCE6C9; line=0xD89663; fg=Gold; break;
                case Tab: bg=0; line=0; fg=Muted; break;
                case SelectedTab: bg=0xF8E0C7; line=0; fg=Gold; break;
            }
            if (!enabled) { fg=0xB29D89; bg=0xF0E9DD; line=0xE4D8C6; }
            else if (over)
            {
                if (kind==Go) bg=0x973B26;
                else if (kind==Risk) bg=0xFBD0BB;
                else if (kind==Pick) bg=0xC5E5D3;
                else if (kind==Marked || kind==SelectedTab) bg=0xF8D4AB;
                else { bg=0xF7E5CC; fg=Text; }
            }
            if (bg!=0) Tile(x,y,w,h,bg,line);
            if (kind==SelectedTab) Tile(x+10,y+h-3,w-20,3,Gold);
            int size = kind==Tab || kind==SelectedTab ? 16 : h<30 ? 13 : 14;
            int pad = 0;
            if (icon>=0)
            {
                int d = kind==Tab || kind==SelectedTab ? 19 : 16;
                int dx = label.Length==0 ? (w-d)/2 : Math.Max(7,(w-WidthOf(label,size)-d-8)/2);
                Glyph(x+dx,y+(h-d)/2,d,icon,fg);
                pad = d+7;
            }
            if (label.Length>0) Txt(x+pad+3,y,w-pad-6,h,label,size,fg,1,kind==Go || kind==SelectedTab);
            return Hit(x,y,w,h,enabled);
        }

        private string Search(int x,int y,int w,string query,string placeholder)
        {
            Tile(x,y,w,36,Well,Rim);
            Glyph(x+10,y+10,16,8,Muted);
            query = Field(x+32,y+1,w-67,34,query,"query"+tab);
            if (query.Length==0 && !Focused("query"+tab)) Txt(x+36,y,w-46,36,placeholder,13,Muted);
            if (query.Length>0 && Btn(x+w-32,y+3,29,30,"",Quiet,true,9,"清空搜索")) query="";
            return query;
        }

        private string Number(int x,int y,int w,string value,string id)
        {
            Tile(x,y,w,34,Well,Focused(id) ? Sea : Rim);
            return Field(x+3,y+1,w-6,32,value,id);
        }


    }
}
