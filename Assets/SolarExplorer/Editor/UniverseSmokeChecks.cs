using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SolarExplorer.Editor
{
    [InitializeOnLoad]
    public static class UniverseSmokeChecks
    {
        private const string Key="SolarExplorer.UniverseChecks";
        static UniverseSmokeChecks() { EditorApplication.playModeStateChanged+=OnMode; }
        [MenuItem("Solar Explorer/Run Universe Checks and Previews")]
        public static void Run()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before running atlas checks.");
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ProjectChecks.Validate(); EditorSceneManager.OpenScene(ProjectChecks.ScenePath);
            SessionState.SetBool(Key,true); EditorApplication.EnterPlaymode();
        }
        private static void OnMode(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key,false)) return;
            SessionState.SetBool(Key,false); new GameObject("Universe checks").AddComponent<UniverseSmokeDriver>();
        }
    }

    public sealed class UniverseSmokeDriver : MonoBehaviour
    {
        private bool failed;
        private SolarSystemBootstrap owner;
        private UniverseExplorer atlas;
        private Camera cameraView,overlay;
        private RenderTexture target;
        private void Awake() { Application.logMessageReceived+=OnLog; }
        private void OnDestroy() { Application.logMessageReceived-=OnLog; }
        private void OnLog(string message,string stack,LogType type) { if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) failed=true; }
        private IEnumerator Start()
        {
            yield return null;
            try { Object.FindFirstObjectByType<SolarSystemBootstrap>().Intro?.Finish(); Check(); } catch(Exception error) { failed=true; Debug.LogException(error); }
            Debug.Log(failed?"UNIVERSE_CHECKS_FAILED":"UNIVERSE_CHECKS_PASSED");
            if(Application.isBatchMode) EditorApplication.Exit(failed?1:0); else EditorApplication.isPlaying=false;
        }
        private void Check()
        {
            owner=Object.FindFirstObjectByType<SolarSystemBootstrap>(); atlas=owner.Universe; cameraView=owner.CameraRig.GetComponent<Camera>();
            owner.CameraRig.enabled=false; atlas.AutomaticTravel=false; atlas.UI.AutomaticLayout=false; owner.Interface.AutomaticLayout=false;
            overlay=new GameObject("Atlas preview overlay",typeof(Camera)).GetComponent<Camera>(); overlay.enabled=false;
            overlay.clearFlags=CameraClearFlags.Depth; overlay.cullingMask=1<<5; overlay.nearClipPlane=0.01f; overlay.farClipPlane=1; overlay.fieldOfView=cameraView.fieldOfView;
            cameraView.cullingMask&=~(1<<5);
            foreach(var canvas in new[]{owner.Interface.Canvas,atlas.UI.Canvas})
            { canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=overlay; canvas.planeDistance=0.1f; }
            string folder=Path.GetFullPath("Logs/UniversePreviews"); Directory.CreateDirectory(folder);
            foreach(var dimensions in new[]{new Vector2Int(1440,900),new Vector2Int(1920,1080),new Vector2Int(1024,640),new Vector2Int(390,844),new Vector2Int(844,390),new Vector2Int(1024,768),new Vector2Int(768,1024)})
            {
                target=new RenderTexture(dimensions.x,dimensions.y,24) {antiAliasing=4}; target.Create();
                cameraView.targetTexture=overlay.targetTexture=target; cameraView.aspect=overlay.aspect=(float)dimensions.x/dimensions.y;
                Rect safe=dimensions.x==390?new Rect(0,34,390,763):dimensions.x==844?new Rect(44,21,756,369):new Rect(0,0,dimensions.x,dimensions.y);
                owner.Interface.ApplyLayout(dimensions.x,dimensions.y,safe,dimensions.x<1100); atlas.UI.ApplyLayout(dimensions.x,dimensions.y,safe);
                owner.CameraRig.Snap(); Vector3 solarHome=cameraView.transform.position;
                SolarFlightChecks.FromOverview(owner,overlay,safe,Settle);
                CheckTouchNavigation();
                if(dimensions.x==1440) CheckZoomOut();
                owner.Interface.GalaxyButton.onClick.Invoke();
                Require(owner.InteractionLocked && atlas.IsCrossing,"Leaving the Solar System must lock input.");
                atlas.OpenSystem("trappist-1"); owner.SelectPlanet(2); owner.CameraRig.ZoomBy(2);
                Settle(); Require(atlas.View==UniverseView.MilkyWay && !owner.SolarWorld.activeSelf,"Milky Way view must replace the solar scene.");
                CheckUI(safe); Capture(folder,"milky-way",dimensions.x);
                SolarFlightChecks.FromGalaxy(owner,overlay,safe,Settle,name=>Capture(folder,name,dimensions.x));
                var beacon=atlas.CurrentScene.Targets[0]; Physics.SyncTransforms();
                atlas.SelectAt(cameraView.WorldToScreenPoint(beacon.transform.position)); Settle();
                Require(atlas.View==UniverseView.Neighborhood,"The Milky Way's solar-neighborhood marker must be selectable.");
                Capture(folder,"nearby-stars",dimensions.x);
                atlas.UI.PrimaryButton.onClick.Invoke(); Settle();
                Require(atlas.View==UniverseView.MilkyWay,"Milky Way must open the galaxy, not our Solar System.");
                atlas.UI.PrimaryButton.onClick.Invoke(); Settle();
                Require(atlas.View==UniverseView.Neighborhood,"The Milky Way must lead back to the Solar Neighborhood.");
                TapTarget("trappist-1"); Settle();
                Require(atlas.CurrentScene.Targets.Count==8 && atlas.InStarSystem,"TRAPPIST-1 must contain its star and seven planets.");
                CheckSystemArt(); CheckUI(safe); Capture(folder,"trappist-system",dimensions.x);
                atlas.UI.NavigationButtons[0].onClick.Invoke(); Settle();
                Require(atlas.View==UniverseView.Planet && atlas.SelectedId=="trappist-1","The star control must focus the host star.");
                if(dimensions.x==1440) Capture(folder,"trappist-star",dimensions.x);
                RightClick(); Settle();
                Require(atlas.View==UniverseView.StarSystem && atlas.SystemId=="trappist-1","Right-click must restore the host system from its star.");
                foreach(var planet in atlas.Catalog.systems[0].planets)
                {
                    atlas.Select(planet.article.id);
                    Require(owner.InteractionLocked,"Exoplanet travel must lock input.");
                    string selected=atlas.SelectedId; atlas.Home(); atlas.Back(); atlas.Select("trappist-1");
                    Require(atlas.SelectedId==selected,"Travel must ignore navigation commands.");
                    Settle(); Require(atlas.View==UniverseView.Planet && atlas.SelectedId==planet.article.id,"Exoplanet selection must arrive at its destination.");
                    foreach(var guide in atlas.CurrentScene.OrbitGuides) Require(!guide.enabled,"Orbital guides must stay out of planet close-ups.");
                    TestTouch(); CheckUI(safe);
                    if(planet.article.id=="trappist-e" || dimensions.x==1440) Capture(folder,planet.article.id,dimensions.x);
                }
                // The X restores the system, including its guides and direct world selection.
                atlas.UI.CloseButton.onClick.Invoke(); Settle();
                Require(atlas.View==UniverseView.StarSystem,"The planet X must return to its system.");
                foreach(var guide in atlas.CurrentScene.OrbitGuides) Require(guide.enabled,"System overview must restore its orbital guides.");
                foreach(var planet in atlas.Catalog.systems[0].planets)
                {
                    TapTarget(planet.article.id); Settle();
                    Require(atlas.SelectedId==planet.article.id,"A tap must select "+planet.article.id+" at "+dimensions);
                    atlas.Back(); Settle();
                }
                atlas.Back(); Settle();
                Require(atlas.View==UniverseView.Neighborhood,"Back must restore the neighborhood.");
                TapTarget("proxima-centauri"); Settle(); CheckSystemArt(); Capture(folder,"proxima-system",dimensions.x);
                TapTarget("proxima-b"); Settle(); TestTouch();
                Capture(folder,"proxima-b",dimensions.x);
                TestPause(); RightClick(); Settle();
                Require(atlas.View==UniverseView.StarSystem && atlas.SystemId=="proxima-centauri","Right-click must stay in Proxima Centauri.");
                RightClick(); Settle(); Require(atlas.View==UniverseView.Neighborhood,"System overview must pull back to the Solar Neighborhood.");
                RightClick(); Settle(); Require(atlas.View==UniverseView.LocalGroup,"The next right-click must jump straight to Nearby Galaxies.");
                RightClick(); Require(!atlas.IsCrossing && atlas.View==UniverseView.LocalGroup,"Widest view must not wrap to our Solar System.");
                atlas.Home(); Settle();
                Require(atlas.View==UniverseView.SolarSystem && owner.SolarWorld.activeSelf && !owner.CameraRig.MapMode && !atlas.UI.Canvas.gameObject.activeSelf,"Home must fully restore the original Solar System.");
                Require(Vector3.Distance(solarHome,cameraView.transform.position)<0.02f,"Home must restore the original solar overview framing.");
                atlas.OpenMilkyWay(); Settle(); atlas.UI.BackButton.onClick.Invoke(); Settle();
                Require(atlas.View==UniverseView.LocalGroup && atlas.CurrentScene.Targets.Count==5,"Zoom Out from Milky Way must expose five nearby galaxies.");
                CheckUI(safe); Capture(folder,"local-group",dimensions.x);
                foreach(var galaxy in atlas.Catalog.galaxies)
                {
                    TapTarget(galaxy.id); Settle(); Require(atlas.SelectedId==galaxy.id,"Tap on "+galaxy.id+" opened "+atlas.SelectedId+" at "+dimensions);
                    if(galaxy.id=="andromeda" || galaxy.id=="large-magellanic-cloud") Capture(folder,galaxy.id,dimensions.x);
                    atlas.Back(); Settle(); Require(atlas.View==UniverseView.LocalGroup,"A galaxy's X/up action must return to the Local Group.");
                }
                owner.ToggleMotion(); atlas.OpenGalaxy("milky-way");
                Require(!owner.InteractionLocked && atlas.View==UniverseView.MilkyWay,"Instant motion must finish scale transitions immediately.");
                atlas.Home(); Require(!owner.InteractionLocked && atlas.View==UniverseView.SolarSystem,"Instant return home must also unlock immediately."); owner.ToggleMotion();
                Debug.Log("UNIVERSE_LAYOUT_PASSED: "+dimensions.x+"x"+dimensions.y+"; five galaxies, nearby stars, seven TRAPPIST-1 planets, Proxima b, touch orbit/pinch, source scrolling, travel locks, pause, instant travel and home restoration.");
                cameraView.targetTexture=overlay.targetTexture=null; target.Release(); Destroy(target);
            }
        }
        private void RightClick()
        {
            var input=owner.GetComponent<ExplorerInput>(); var point=Vector2.Scale(owner.CameraRig.FocusViewport,new Vector2(target.width,target.height));
            input.ProcessRightMouse(point,true,false);
            input.ProcessRightMouse(point+Vector2.one,false,true);
        }
        private void TapTarget(string id)
        {
            var body=atlas.CurrentScene.Targets.Find(t=>t.Id==id);
            var input=owner.GetComponent<ExplorerInput>();
            var size=new Vector2(target.width,target.height);
            Vector2 point=cameraView.WorldToScreenPoint(body.transform.position);
            Require(new Rect(Vector2.zero,size).Contains(point) && !ExplorerInput.OverInterface(point),id+" must be clear of the interface at "+size);
            input.ProcessTouches(Array.Empty<TouchContact>(),0,0,size);
            input.ProcessTouches(new[]{new TouchContact(0,point,TouchPhase.Began)},1,.01f,size);
            input.ProcessTouches(new[]{new TouchContact(0,point,TouchPhase.Ended)},1,.12f,size);
            Require(atlas.IsCrossing || atlas.SelectedId==id,"Missed tap on "+id+" at "+size);
        }
        private void CheckSystemArt()
        {
            Require(cameraView.clearFlags==CameraClearFlags.Skybox && RenderSettings.skybox!=null,"A star system needs the panoramic sky.");
            foreach(var body in atlas.CurrentScene.Targets)
            {
                var material=body.SpinningSurface.GetComponent<Renderer>().sharedMaterial;
                Require(material.mainTexture!=null && material.mainTexture.width>=4096,"Missing high-resolution surface on "+body.Id);
                if(body.Id!=atlas.SystemId)
                    Require(material.GetTexture("_Strata")!=null && material.GetTexture("_Clouds")!=null,"Missing relief or clouds on "+body.Id);
            }
        }
        private void CheckTouchNavigation()
        {
            var input=owner.GetComponent<ExplorerInput>();
            var size=new Vector2(target.width,target.height);
            void TapBack()
            {
                Vector2 point=Vector2.Scale(owner.CameraRig.FocusViewport,size);
                var offset=Vector2.right*Mathf.Min(size.x,size.y)*.06f;
                void Send(float t,TouchPhase phase)
                {
                    input.ProcessTouches(new[]{new TouchContact(5,point-offset,phase),new TouchContact(7,point+offset,phase)},2,t,size);
                }
                input.ProcessTouches(Array.Empty<TouchContact>(),0,0,size);
                Send(.01f,TouchPhase.Began);
                Send(.15f,TouchPhase.Ended);
                Settle();
            }
            owner.SelectPlanet(2); Settle();
            TapBack(); Require(owner.SelectedIndex==-1 && !atlas.Active,"Two-finger Back should leave Earth.");
            TapBack(); Require(atlas.View==UniverseView.Neighborhood,"Two-finger Back should open the neighborhood.");
            Require(atlas.CurrentScene.Targets.Count==3,"The neighborhood needs all three stars.");
            foreach(var star in atlas.CurrentScene.Targets)
            {
                var glow=star.transform.Find("Stellar corona");
                Require(glow && glow.GetComponent<MeshFilter>().sharedMesh && !glow.GetComponent<Collider>(),"Stellar glow must render without a physics component.");
                Require(star.SpinningSurface.GetComponent<SphereCollider>().enabled,"The star itself must remain selectable.");
            }
            TapBack(); Require(atlas.View==UniverseView.LocalGroup,"Two-finger Back should skip directly to nearby galaxies.");
            atlas.OpenMilkyWay(); Settle();
            atlas.UI.PrimaryButton.onClick.Invoke(); Settle();
            TapTarget("solar"); Settle();
            Require(!atlas.Active && owner.SolarWorld.activeSelf,"Tapping our Sun in the neighborhood must restore our Solar System.");
            var zoomOut=Array.Find(owner.Interface.Canvas.GetComponentsInChildren<Button>(),button=>button.name=="ZOOM OUT");
            Require(zoomOut && zoomOut.IsInteractable(),"Solar overview should have a working Zoom Out button.");
            zoomOut.onClick.Invoke(); Settle();
            Require(atlas.View==UniverseView.Neighborhood,"Zoom Out from our Solar System must show all three stars.");
            atlas.UI.BackButton.onClick.Invoke(); Settle();
            Require(atlas.View==UniverseView.LocalGroup,"Zoom Out from the neighborhood must reach nearby galaxies.");
            var menu=Array.Find(atlas.UI.Canvas.GetComponentsInChildren<Button>(),button=>button.name=="MENU");
            Require(menu && menu.IsInteractable(),"The widest map must still have a Menu button.");
            menu.onClick.Invoke();
            Require(owner.Menu.IsOpen && owner.InteractionLocked,"Atlas menu must block navigation behind it.");
            var home=Array.Find(owner.Menu.transform.Find("Explorer menu").GetComponentsInChildren<Button>(),button=>button.name=="OUR SOLAR SYSTEM");
            home.onClick.Invoke(); Settle();
            Require(!owner.Menu.IsOpen && !atlas.Active && owner.SelectedIndex<0,"Menu Home should return to our Solar System.");
            Debug.Log("TOUCH_NAVIGATION_PASSED "+target.width+"x"+target.height);
        }

        private void CheckZoomOut()
        {
            var input=owner.GetComponent<ExplorerInput>(); var point=Vector2.Scale(owner.CameraRig.FocusViewport,new Vector2(target.width,target.height));
            owner.SelectPlanet(2); RightClick(); Settle();
            Require(owner.SelectedIndex==2,"Cannot leave a planet while still traveling to it.");
            var angle=cameraView.transform.rotation;
            input.ProcessRightMouse(point,true,false);
            input.ProcessRightMouse(point+Vector2.right*65,false,false);
            input.ProcessRightMouse(point+Vector2.right*65,false,true); Settle();
            Require(owner.SelectedIndex==2 && Quaternion.Angle(angle,cameraView.transform.rotation)>1,"Right drag must still orbit without zooming out.");
            input.ProcessRightMouse(point,true,false);
            input.ProcessRightMouse(point+Vector2.right*50,false,false);
            input.ProcessRightMouse(point,false,true); Settle();
            Require(owner.SelectedIndex==2,"Dragging back to the starting point must not turn a drag into a click.");
            // Render once so the newly opened article receives UI raycast depths.
            foreach(var child in owner.Interface.Canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=5;
            overlay.Render();
            Vector2 overButton=RectTransformUtility.WorldToScreenPoint(overlay,owner.Interface.ResetButton.transform.position);
            Require(ExplorerInput.OverInterface(overButton),"Reset View must receive pointer events.");
            input.ProcessRightMouse(overButton,true,false);
            input.ProcessRightMouse(overButton,false,true); Settle();
            Require(owner.SelectedIndex==2,"Right-clicking the article controls must not leave Earth.");
            RightClick(); Settle(); Require(owner.SelectedIndex<0 && !atlas.Active,"Right-click must leave Earth for our Solar System.");
            RightClick(); Settle(); Require(atlas.View==UniverseView.Neighborhood,"Solar overview must zoom out to the Solar Neighborhood.");
            RightClick(); Settle(); Require(atlas.View==UniverseView.LocalGroup,"Solar Neighborhood must zoom out directly to Nearby Galaxies.");
            atlas.OpenGalaxy("milky-way"); Settle(); RightClick(); Settle();
            Require(atlas.View==UniverseView.LocalGroup,"Right-clicking a galaxy must return to Nearby Galaxies.");
            atlas.Home(); Settle();
        }
        private void Settle()
        {
            for(int frame=0;frame<160;frame++)
            {
                atlas.AdvanceTravel(1f/60); owner.CameraRig.AdvanceMotion(1f/60);
                Vector3 position=cameraView.transform.position;
                Require(float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z),"Camera must remain finite.");
                if(atlas.InStarSystem && atlas.CurrentScene!=null) foreach(var body in atlas.CurrentScene.Targets)
                    Require(Vector3.Distance(position,body.transform.position)>body.Radius+0.05f,"Camera may not enter an exoplanet or its star.");
            }
            Require(!owner.InteractionLocked,"Atlas travel must finish in a bounded duration.");
            // The checks advance the camera without waiting for a normal UI LateUpdate.
            owner.Interface.RefreshInteractionState(); owner.Interface.RefreshProjectedLabels();
            atlas.UI.Refresh(); atlas.UI.RefreshMarkers(); Canvas.ForceUpdateCanvases(); Physics.SyncTransforms();
        }
        private void TestTouch()
        {
            var input=owner.GetComponent<ExplorerInput>(); var rig=owner.CameraRig;
            Vector2 size=new Vector2(target.width,target.height),center=Vector2.Scale(rig.FocusViewport,size);
            input.ProcessTouches(Array.Empty<TouchContact>(),0,0,size);
            Quaternion before=cameraView.transform.rotation;
            Require(!ExplorerInput.OverInterface(center),"The selected exoplanet must be touchable clear of UI.");
            input.ProcessTouches(new[]{new TouchContact(0,center,TouchPhase.Began)},1,1,size);
            input.ProcessTouches(new[]{new TouchContact(0,center+Vector2.right*size.x*0.12f,TouchPhase.Moved)},1,1.2f,size);
            input.ProcessTouches(new[]{new TouchContact(0,center+Vector2.right*size.x*0.12f,TouchPhase.Ended)},1,1.3f,size);
            rig.AdvanceMotion(1); Require(Quaternion.Angle(before,cameraView.transform.rotation)>10,"One finger must rotate around an exoplanet.");
            input.ProcessTouches(new[]{new TouchContact(0,center-Vector2.right*20,TouchPhase.Began),new TouchContact(1,center+Vector2.right*20,TouchPhase.Began)},2,2,size);
            input.ProcessTouches(new[]{new TouchContact(0,center-Vector2.right*40,TouchPhase.Moved),new TouchContact(1,center+Vector2.right*40,TouchPhase.Moved)},2,2.2f,size);
            input.ProcessTouches(Array.Empty<TouchContact>(),0,2.3f,size);
            Require(rig.Zoom<0.6f,"Two fingers must zoom into an exoplanet.");
            input.ProcessTouches(new[]{new TouchContact(0,center-Vector2.right*50,TouchPhase.Began),new TouchContact(1,center+Vector2.right*50,TouchPhase.Began)},2,3,size);
            input.ProcessTouches(new[]{new TouchContact(0,center-Vector2.right*15,TouchPhase.Moved),new TouchContact(1,center+Vector2.right*15,TouchPhase.Moved)},2,3.2f,size);
            input.ProcessTouches(Array.Empty<TouchContact>(),0,3.3f,size);
            rig.AdvanceMotion(1);
            Require(rig.Zoom==1.3f && atlas.View==UniverseView.Planet,"Pinching together should move beyond the arrival distance while staying on the exoplanet.");
            rig.ResetView(); Settle();
            Require(rig.Zoom==1,"Reset must restore the original exoplanet distance.");
        }
        private void CheckUI(Rect safe)
        {
            Canvas.ForceUpdateCanvases();
            foreach(var button in new[]{atlas.UI.CloseButton,atlas.UI.PrimaryButton,atlas.UI.BackButton})
            {
                if(!button.gameObject.activeInHierarchy) continue;
                var corners=new Vector3[4]; button.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach(var corner in corners) { Vector2 point=RectTransformUtility.WorldToScreenPoint(overlay,corner); Require(safe.Contains(point),"Atlas controls must remain within the safe area."); }
            }
            Require(atlas.UI.SourceButton.transform.GetSiblingIndex()==atlas.UI.ArticleScroll.content.childCount-1,"NASA link must be the last article item.");
            atlas.UI.ArticleScroll.verticalNormalizedPosition=0; Canvas.ForceUpdateCanvases();
            Require(atlas.UI.ArticleScroll.viewport.rect.Contains(atlas.UI.ArticleScroll.viewport.InverseTransformPoint(atlas.UI.SourceButton.transform.position)),"The NASA link must be reachable by scrolling.");
            atlas.UI.ArticleScroll.verticalNormalizedPosition=1;
        }
        private void TestPause()
        {
            var surface=atlas.CurrentScene.Targets[1].SpinningSurface; Quaternion before=surface.rotation;
            owner.AdvanceWorldAnimation(2); Require(Quaternion.Angle(before,surface.rotation)>5,"Exoplanets must animate while idle.");
            owner.TogglePause(); before=surface.rotation; owner.AdvanceWorldAnimation(2); Require(Quaternion.Angle(before,surface.rotation)<0.001f,"Pause must freeze exoplanet animation."); owner.TogglePause();
        }
        private void Capture(string folder,string name,int width)
        {
            atlas.UI.RefreshMarkers(); Canvas.ForceUpdateCanvases();
            foreach(var canvas in new[]{owner.Interface.Canvas,atlas.UI.Canvas}) foreach(var child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=5;
            cameraView.Render(); overlay.Render(); var previous=RenderTexture.active; RenderTexture.active=target;
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,target.width,target.height),0,0); image.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+"-"+width+".png"),image.EncodeToPNG()); RenderTexture.active=previous; Destroy(image);
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
    }
}
