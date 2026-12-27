using System.Collections.Generic;
using UnityEngine;
using FocusLab;

namespace FocusUnity
{
    public sealed class OpticsLab : MonoBehaviour, ISurface
    {
        Interface view;
        Session session;
        Texture2D hero, disc;
        Font sans, serif;
        AudioSource speaker;
        readonly Dictionary<string,AudioClip> cues=new Dictionary<string,AudioClip>();
        readonly Dictionary<int,GUIStyle> styles=new Dictionary<int,GUIStyle>();

        void Awake()
        {
            Application.targetFrameRate=60;
            Camera cam=gameObject.AddComponent<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Tint(Interface.Ink);cam.cullingMask=0;
            gameObject.AddComponent<AudioListener>();speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;
            foreach(string cue in new[]{"tap","miss","success"})cues[cue]=Resources.Load<AudioClip>(cue);
            hero=Resources.Load<Texture2D>("OpticalBench");disc=new Texture2D(32,32,TextureFormat.RGBA32,false);
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float a=Mathf.Clamp01(15.6f-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f)));
                disc.SetPixel(x,y,new Color(1,1,1,a));
            }
            disc.Apply();disc.wrapMode=TextureWrapMode.Clamp;
            sans=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18);
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman"},32);
            IBeam[] rays=new IBeam[3];var prefab=Resources.Load<GameObject>("RayChannel");
            for(int i=0;i<rays.Length;i++){var ray=Instantiate(prefab,transform).GetComponent<RayChannel>();ray.Channel=i;ray.name="Ray "+(i+1);rays[i]=ray;}
            session=new Session(new Journal(Application.persistentDataPath));
            session.Audio=cue=>{if(cues[cue]!=null)speaker.PlayOneShot(cues[cue],.55f);};
            session.Quit=Quit;view=new Interface(session,rays);
        }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
        void Update(){view.Tick(Time.unscaledDeltaTime);}
        void OnApplicationFocus(bool focus){if(!focus && view!=null)view.Up();}
        void OnDestroy(){if(disc!=null)Destroy(disc);if(sans!=null)Destroy(sans);if(serif!=null)Destroy(serif);}
        static Color32 Tint(int c){return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);}
        void OnGUI()
        {
            float k=Mathf.Min(Screen.width/1280f,Screen.height/760f);if(k<=0)return;
            Vector2 offset=new Vector2((Screen.width-1280*k)/2,(Screen.height-760*k)/2);
            Event e=Event.current;var p=(e.mousePosition-offset)/k;
            if(e.type==EventType.MouseDown && e.button==0){view.Down(p.x,p.y);e.Use();}
            else if(e.type==EventType.MouseDrag||e.type==EventType.MouseMove){view.Move(p.x,p.y);e.Use();}
            else if(e.type==EventType.MouseUp){view.Up();e.Use();}
            else if(e.type==EventType.KeyDown){view.Key(e.keyCode.ToString());e.Use();}
            if(e.type!=EventType.Repaint)return;
            var old=GUI.matrix;var oldColor=GUI.color;
            GUI.matrix=Matrix4x4.TRS(new Vector3(offset.x,offset.y,0),Quaternion.identity,new Vector3(k,k,1));
            view.Paint(this);GUI.matrix=old;GUI.color=oldColor;
        }
        public void Box(float x,float y,float w,float h,int c)
        {GUI.color=Tint(c);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);}
        public void Dot(float x,float y,float r,int c)
        {GUI.color=Tint(c);GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2),disc);}
        public void Line(float x,float y,float u,float v,float width,int c)
        {
            var old=GUI.matrix;Vector2 delta=new Vector2(u-x,v-y);
            float angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,angle),Vector3.one);
            Box(0,-width/2,delta.magnitude,width,c);GUI.matrix=old;
        }
        public void Text(string s,float x,float y,float w,float h,int size,int c,bool bold,bool useSerif)
        {
            int key=size*4+(bold?1:0)+(useSerif?2:0);GUIStyle style;
            if(!styles.TryGetValue(key,out style))
            {
                style=new GUIStyle();style.font=useSerif?serif:sans;style.fontSize=size;
                style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;style.clipping=TextClipping.Clip;
                style.alignment=TextAnchor.UpperLeft;styles.Add(key,style);
            }
            GUI.color=Color.white;style.normal.textColor=Tint(c);GUI.Label(new Rect(x,y,w,h),s,style);
        }
        public void Art(float x,float y,float w,float h)
        {GUI.color=Color.white;GUI.DrawTexture(new Rect(x,y,w,h),hero,ScaleMode.ScaleAndCrop);}
    }
}
