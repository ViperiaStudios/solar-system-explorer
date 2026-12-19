using UnityEngine;
using UnityEngine.UI;
using static SolarExplorer.InterfaceTheme;

namespace SolarExplorer
{
    // One overlay for both the solar view and the atlas. The menu stays inside
    // the safe area while its input shield extends to every edge of the screen.
    public sealed class ExplorerMenu : MonoBehaviour
    {
        private SolarSystemBootstrap owner;
        private Canvas canvas;
        private RectTransform panel,actions,confirmation,cycle;
        private Text guide;
        private Button resetButton;
        private Rect lastSafe;
        public bool IsOpen => canvas!=null && canvas.gameObject.activeSelf;

        public static RectTransform AddButton(InterfaceTheme theme,Transform header,SolarSystemBootstrap owner)
        {
            var button=theme.Button("MENU",header,()=>owner.Menu.Open());
            button.GetComponentInChildren<Text>().color=Accent;
            return button.GetComponent<RectTransform>();
        }

        public static void LayoutHeader(RectTransform button,Text brand,Text location,bool portrait,bool compact,bool views)
        {
            float right=portrait?(views?.46f:1):(!views?.43f:compact?.22f:.205f);
            var top=new Vector2(0,1);
            var end=new Vector2(right,1);
            float width=compact?60:74;
            Place(button,top,top,new Vector2(0,portrait?-45:-59),new Vector2(width,portrait?0:-5));
            brand.alignment=TextAnchor.MiddleLeft;
            brand.text="SOLAR EXPLORER";
            brand.fontSize=compact?14:18;
            brand.resizeTextForBestFit=true;
            brand.resizeTextMinSize=9;
            brand.resizeTextMaxSize=brand.fontSize;
            brand.horizontalOverflow=HorizontalWrapMode.Wrap;
            brand.verticalOverflow=VerticalWrapMode.Truncate;
            Place(brand.rectTransform,top,end,new Vector2(width+10,portrait?-20:-28),new Vector2(-6,portrait?0:-5));
            location.alignment=TextAnchor.MiddleLeft;
            location.resizeTextForBestFit=true;
            location.resizeTextMinSize=9;
            location.resizeTextMaxSize=compact?11:12;
            location.verticalOverflow=VerticalWrapMode.Truncate;
            Place(location.rectTransform,top,end,new Vector2(width+10,portrait?-45:-59),new Vector2(-6,portrait?-20:-28));
        }

        public void Initialize(SolarSystemBootstrap system)
        {
            owner=system;
            var root=Box("Explorer menu",transform);
            canvas=root.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=50;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var theme=new InterfaceTheme();
            var shade=Box("Backdrop",root);
            shade.gameObject.AddComponent<Image>().color=new Color(.002f,.012f,.024f,.78f);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            panel=Box("Menu panel",root);
            theme.Surface(panel,Panel).Border=Accent;
            actions=Box("Actions",panel);
            Title(theme,actions,"SOLAR EXPLORER");
            var close=theme.Button("X",actions,Close);
            close.GetComponentInChildren<Text>().fontSize=22;
            Place(close.GetComponent<RectTransform>(),Vector2.one,Vector2.one,new Vector2(-62,-60),new Vector2(-14,-12));
            guide=theme.Label("",actions,16,Ink);
            guide.alignment=TextAnchor.MiddleLeft;
            Row(guide.rectTransform,65,142);
            Row(theme.Button("OUR SOLAR SYSTEM",actions,()=>{Close(); owner.Home();}).GetComponent<RectTransform>(),151,203);
            cycle=Box("Cycle worlds",actions);
            Row(cycle,211,263);
            var previous=theme.Button("PREVIOUS WORLD",cycle,()=>{Close(); owner.Cycle(-1);});
            var next=theme.Button("NEXT WORLD",cycle,()=>{Close(); owner.Cycle(1);});
            Place(previous.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.5f,1),Vector2.zero,new Vector2(-4,0));
            Place(next.GetComponent<RectTransform>(),new Vector2(.5f,0),Vector2.one,new Vector2(4,0),Vector2.zero);
            var reset=theme.Button("RESET VIEW",actions,()=>{Close(); owner.CameraRig.ResetView();});
            Row(reset.GetComponent<RectTransform>(),211,263);
            reset.name="Reset atlas";
            resetButton=reset;
#if UNITY_IOS && !UNITY_EDITOR
            const string exitLabel="HOW TO EXIT";
#else
            const string exitLabel="QUIT";
#endif
            var exit=theme.Button(exitLabel,actions,()=>Confirm(true),new Color(.24f,.078f,.049f,.95f));
            Row(exit.GetComponent<RectTransform>(),271,323);
            confirmation=Box("Exit",panel);
#if UNITY_IOS && !UNITY_EDITOR
            Title(theme,confirmation,"LEAVE SOLAR EXPLORER");
            const string message="Swipe up from the bottom edge to go to the Home Screen. If your device has a Home button, press it once.";
            Row(theme.Button("RETURN TO EXPLORER",confirmation,Close).GetComponent<RectTransform>(),271,323);
#else
            Title(theme,confirmation,"QUIT SOLAR EXPLORER?");
#if UNITY_ANDROID && !UNITY_EDITOR
            const string message="Leave the app and pause the music? You can return from your recent apps.";
#else
            const string message="Close Solar Explorer and end this session?";
#endif
            Row(theme.Button("CANCEL",confirmation,()=>Confirm(false)).GetComponent<RectTransform>(),211,263);
            Row(theme.Button("QUIT",confirmation,Quit,new Color(.24f,.078f,.049f,.95f)).GetComponent<RectTransform>(),271,323);
#endif
            var note=theme.Label(message,confirmation,18,Ink);
            note.alignment=TextAnchor.MiddleLeft;
            Row(note.rectTransform,70,200);
            root.gameObject.SetActive(false);
        }

        private static void Title(InterfaceTheme theme,Transform container,string title)
        {
            var text=theme.Label(title,container,22,Accent,true);
            text.alignment=TextAnchor.MiddleLeft;
            Row(text.rectTransform,14,58);
        }
        private static void Row(RectTransform rect,float top,float bottom)
            => Place(rect,Vector2.up,Vector2.one,new Vector2(20,-bottom),new Vector2(-20,-top));

        public void Open()
        {
            if(owner.InteractionLocked) return;
            cycle.gameObject.SetActive(!owner.Universe.Active);
            resetButton.gameObject.SetActive(owner.Universe.Active);
            guide.text=SolarSystemBootstrap.TouchLayout
                ?"Tap to explore. Drag to rotate.\nPinch to zoom. Tap with two fingers to go back.\nSwipe the destinations or scroll an article."
                :"Click to explore. Drag to rotate.\nScroll to zoom. Right-click to go back.\nPress Space to pause or resume motion.";
            Confirm(false);
            canvas.gameObject.SetActive(true);
            Fit(Screen.safeArea);
            RefreshInput();
        }

        public void Fit(Rect safe)
        {
            lastSafe=safe;
            float target=SolarSystemBootstrap.TouchLayout?Mathf.Max(safe.width,safe.height)/800f:Mathf.Max(1,safe.height/800f);
            float scale=Mathf.Max(.01f,Mathf.Min(safe.width/410f,safe.height/370f,target));
            canvas.scaleFactor=scale;
            Place(panel,Vector2.zero,Vector2.zero,safe.center/scale-new Vector2(190,172),safe.center/scale+new Vector2(190,172));
        }
        private void LateUpdate() { if(IsOpen && lastSafe!=Screen.safeArea) Fit(Screen.safeArea); }
        private void Confirm(bool show)
        {
            actions.gameObject.SetActive(!show);
            confirmation.gameObject.SetActive(show);
        }
        public void Close()
        {
            canvas.gameObject.SetActive(false);
            RefreshInput();
        }
        private void RefreshInput()
        {
            owner.Interface.RefreshInteractionState();
            if(owner.Universe.Active) owner.Universe.UI.Refresh();
        }
        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#elif UNITY_ANDROID
            Close();
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call<bool>("moveTaskToBack",true);
#elif !UNITY_IOS
            Application.Quit();
#endif
        }
    }
}
