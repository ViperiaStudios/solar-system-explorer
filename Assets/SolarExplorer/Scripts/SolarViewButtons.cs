using UnityEngine;
using UnityEngine.UI;
using static SolarExplorer.InterfaceTheme;

namespace SolarExplorer
{
    public sealed class SolarViewButtons
    {
        public Button Traditional { get; }
        public Button Modern { get; }
        private readonly RectTransform group;
        private readonly Text traditionalText,modernText;

        public SolarViewButtons(InterfaceTheme theme,RectTransform header,SolarSystemBootstrap owner)
        {
            group=Box("Solar views",header);
            Traditional=theme.Button("TRADITIONAL VIEW",group,()=>owner.Universe.ChooseSolarView(false));
            Modern=theme.Button("MODERN",group,()=>owner.Universe.ChooseSolarView(true));
            Place(Traditional.GetComponent<RectTransform>(),Vector2.zero,new Vector2(.61f,1),Vector2.zero,new Vector2(-2,0));
            Place(Modern.GetComponent<RectTransform>(),new Vector2(.61f,0),Vector2.one,new Vector2(2,0),Vector2.zero);
            traditionalText=Traditional.GetComponentInChildren<Text>();
            modernText=Modern.GetComponentInChildren<Text>();
            Select(false);
        }

        public void Layout(bool portrait,bool compact)
        {
            if(portrait) Place(group,new Vector2(.46f,1),Vector2.one,new Vector2(0,-45),Vector2.zero);
            else Place(group,new Vector2(compact?.22f:.205f,0),new Vector2(.43f,1),new Vector2(0,5),new Vector2(-10,-5));
            traditionalText.fontSize=modernText.fontSize=compact?11:13;
        }

        public void SetVisible(bool visible) => group.gameObject.SetActive(visible);
        public void Select(bool modern)
        {
            Highlight(Traditional,traditionalText,!modern);
            Highlight(Modern,modernText,modern);
        }
        private static void Highlight(Button button,Text text,bool selected)
        {
            var panel=button.GetComponent<HudPanel>();
            panel.Border=selected?Accent:new Color(.23f,.7f,.8f,.3f);
            panel.color=selected?new Color(.025f,.21f,.27f,.95f):Panel;
            panel.SetVerticesDirty();
            text.color=selected?Accent:Ink;
        }
    }
}
