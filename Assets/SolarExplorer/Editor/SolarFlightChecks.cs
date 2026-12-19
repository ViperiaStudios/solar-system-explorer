using System;
using UnityEngine;

namespace SolarExplorer.Editor
{
    internal static class SolarFlightChecks
    {
        private static void Check(bool ok,string message)
        {
            if(!ok) throw new InvalidOperationException(message);
        }
        private static void CheckButtons(SolarViewButtons buttons,Camera overlay,Rect safe)
        {
            Canvas.ForceUpdateCanvases();
            overlay.Render();
            foreach(var button in new[]{buttons.Traditional,buttons.Modern})
            {
                Check(button.gameObject.activeInHierarchy,"Both view buttons must be visible.");
                var corners=new Vector3[4]; button.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach(var corner in corners)
                    Check(safe.Contains(RectTransformUtility.WorldToScreenPoint(overlay,corner)),button.name+" outside "+safe+" at "+RectTransformUtility.WorldToScreenPoint(overlay,corner));
            }
        }

        public static void FromOverview(SolarSystemBootstrap owner,Camera overlay,Rect safe,Action settle)
        {
            Check(!owner.Flight.Active,"Traditional must be the default.");
            CheckButtons(owner.Interface.Views,overlay,safe);
            owner.Interface.Views.Modern.onClick.Invoke();
            Check(owner.InteractionLocked,"Switching views must lock controls.");
            settle();
            Check(owner.Flight.Active,"Modern button did not start flight.");
            owner.Interface.Views.Traditional.onClick.Invoke(); settle();
            Check(!owner.Universe.Active && !owner.Flight.Active,"Traditional must restore the original overview.");
            foreach(var body in owner.Planets)
                Check(body.transform.position==SolarLayout.Position(body.Index) && body.transform.localScale==Vector3.one,"Restoring the overview must reset every body.");
        }

        public static void FromGalaxy(SolarSystemBootstrap owner,Camera overlay,Rect safe,Action settle,Action<string> capture)
        {
            var atlas=owner.Universe;
            CheckButtons(atlas.UI.Views,overlay,safe);
            atlas.UI.Views.Modern.onClick.Invoke(); settle();
            Check(owner.Flight.Active && !atlas.Active,"Modern must start from the Milky Way.");
            var camera=owner.CameraRig.GetComponent<Camera>();
            var sun=owner.Bodies[SolarSystemBootstrap.SunIndex].transform;
            var start=sun.position; var cameraStart=camera.transform.position;
            var orbits=new Vector3[owner.Planets.Length];
            foreach(var body in owner.Planets) orbits[body.Index]=body.transform.localPosition;
            owner.RefreshVisuals(); capture("modern");
            for(int frame=0;frame<120;frame++)
            {
                owner.AdvanceWorldAnimation(1f/60); owner.CameraRig.AdvanceMotion(1f/60);
                Vector3 p=camera.WorldToViewportPoint(sun.position);
                Check(p.z>0 && p.x>.2f && p.x<.8f && p.y>.2f && p.y<.8f,"Sun left the tracking frame.");
            }
            Check(Vector3.Distance(start,sun.position)>20 && Vector3.Distance(cameraStart,camera.transform.position)>10,"Sun and camera must travel.");
            foreach(var body in owner.Planets)
            {
                var pos=body.transform.localPosition; var previous=orbits[body.Index];
                Check(Vector3.Distance(pos,previous)>1 && Mathf.Abs(pos.magnitude-previous.magnitude)<.01f,"Planet must orbit the moving Sun.");
            }
            owner.RefreshVisuals(); capture("modern-moving");
            owner.TogglePause(); start=sun.position; var earth=owner.Planets[2].transform;
            Vector3 held=earth.position; owner.AdvanceWorldAnimation(1);
            Check(start==sun.position && held==earth.position,"Pause must stop flight and revolution.");
            owner.TogglePause(); owner.ToggleOrbits(); owner.RefreshVisuals();
            Check(owner.OrbitOpacity==0,"The orbits toggle must hide the trails."); owner.ToggleOrbits();
            owner.SelectPlanet(2); settle(); owner.AdvanceWorldAnimation(.35f); owner.CameraRig.AdvanceMotion(.35f);
            Check(Vector2.Distance(camera.WorldToViewportPoint(earth.position),owner.CameraRig.FocusViewport)<.01f,"Earth must stay in focus during flight.");
            atlas.Back(); settle(); Check(owner.Flight.Active && owner.SelectedIndex<0,"Back must restore the flight.");
            // Sample every orbit and cross the coordinate rebase during a long flight.
            for(int sample=0;sample<360;sample++)
            {
                owner.AdvanceWorldAnimation(.25f);
                owner.CameraRig.AdvanceMotion(.25f);
                foreach(var body in owner.Planets)
                {
                    var p=camera.WorldToViewportPoint(body.transform.position);
                    Check(p.z>0 && owner.Interface.FlightViewport.Contains(p),body.name+" drifted behind the controls at "+p);
                }
            }
            owner.Interface.Views.Traditional.onClick.Invoke(); settle();
            Check(!owner.Flight.Active && atlas.View==UniverseView.MilkyWay,"Traditional must restore the Milky Way.");
            Debug.Log("SOLAR_FLIGHT_PASSED "+camera.pixelWidth+"x"+camera.pixelHeight);
        }
    }
}
