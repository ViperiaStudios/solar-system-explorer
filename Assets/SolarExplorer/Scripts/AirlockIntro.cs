using UnityEngine;
using UnityEngine.UI;

namespace SolarExplorer
{
    // Run after the input handlers so the final opening-frame gesture stays consumed.
    [DefaultExecutionOrder(200)]
    public sealed class AirlockIntro : MonoBehaviour
    {
        private SolarSystemBootstrap owner;
        private Material doors;
        private CanvasGroup title, hud;
        private Text space, explorer;
        private float elapsed;
        private int width, height;
        private const float Duration=3.95f;

        public static AirlockIntro Create(SolarSystemBootstrap owner)
        {
            var texture=Resources.Load<Texture2D>("AirlockDoors");
            var shader=Resources.Load<Shader>("Airlock");
            if(!texture || !shader || !shader.isSupported) return null;
            var root=new GameObject("Space Explorer airlock",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            root.transform.SetParent(owner.transform,false);
            var canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=100;
            var intro=root.AddComponent<AirlockIntro>();
            intro.owner=owner;
            intro.hud=owner.Interface.Canvas.gameObject.AddComponent<CanvasGroup>();
            intro.hud.alpha=0;
            var panel=InterfaceTheme.Box("Pressure doors",root.transform).gameObject.AddComponent<RawImage>();
            panel.texture=texture;
            intro.doors=new Material(shader);
            panel.material=intro.doors;
            var logo=InterfaceTheme.Box("Mission insignia",root.transform);
            intro.title=logo.gameObject.AddComponent<CanvasGroup>();
            var theme=new InterfaceTheme();
            intro.space=Word(theme,logo,"S  P  A  C  E",InterfaceTheme.Accent);
            intro.explorer=Word(theme,logo,"E X P L O R E R",InterfaceTheme.Ink);
            intro.Draw(0,Screen.width,Screen.height);
            return intro;
        }

        private static Text Word(InterfaceTheme theme,Transform parent,string text,Color color)
        {
            var word=theme.Label(text,parent,64,color,true);
            word.alignment=TextAnchor.MiddleCenter;
            word.horizontalOverflow=HorizontalWrapMode.Overflow;
            var shadow=word.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,.015f,.035f,.95f);
            shadow.effectDistance=new Vector2(0,-2);
            return word;
        }

        private static float Ease(float a,float b,float time) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));

        private void Update()
        {
            elapsed+=Mathf.Min(Time.unscaledDeltaTime,.05f);
            Draw(elapsed,Screen.width,Screen.height);
            if(elapsed>=Duration) Finish();
        }

        private void Draw(float t,int w,int h)
        {
            if(width!=w || height!=h)
            {
                width=w; height=h;
                doors.SetFloat("_Aspect",w/(float)Mathf.Max(1,h));
                float unit=Mathf.Min(h,w*1.5f);
                space.fontSize=Mathf.RoundToInt(unit*.049f);
                explorer.fontSize=Mathf.RoundToInt(unit*.082f);
                space.rectTransform.anchoredPosition=Vector2.up*(unit*.035f);
                explorer.rectTransform.anchoredPosition=Vector2.down*(unit*.041f);
            }
            float opacity=Ease(.08f,.56f,t)*(1-Ease(1.42f,1.93f,t));
            title.alpha=opacity;
            doors.SetFloat("_Title",opacity);
            doors.SetFloat("_Clock",t);
            // Release the seal, hold a hairline gap, then accelerate the sliding leaves.
            float travel=.012f*Ease(2.02f,2.17f,t)+.988f*Ease(2.26f,3.72f,t);
            doors.SetFloat("_Open",travel);
            hud.alpha=Ease(3.25f,Duration,t);
        }

        public void Finish()
        {
            if(!enabled) return;
            enabled=false;
            hud.alpha=1;
            Destroy(hud);
            owner.Intro=null;
            owner.Interface.RefreshInteractionState();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy() { if(doors) Destroy(doors); }
    }
}
