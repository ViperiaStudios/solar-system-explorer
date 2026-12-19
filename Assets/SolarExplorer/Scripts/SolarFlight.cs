using UnityEngine;

namespace SolarExplorer
{
    // A time-compressed travelling view. Each trail samples the same orbit as
    // its planet, at earlier instants along the Sun's path through space.
    public sealed class SolarFlight
    {
        private const int Samples=240;
        private const float Speed=15f;
        private const float PlanetScale=.34f;
        private static readonly float[] radii={36,46,58,69,85,114,136,149};
        private static readonly float[] periods={5.2f,7.3f,9.6f,12.4f,16,20,24,29};
        private static readonly float[] phases={142,31,236,97,291,178,54,342};
        private readonly PlanetBody[] planets;
        private readonly Transform world;
        private readonly GameObject paths;
        private readonly LineRenderer[] lines;
        private readonly Vector3[] samples=new Vector3[Samples];
        private readonly Material trail;
        private double seconds;
        public bool Active { get; private set; }
        public float Distance => (float)(seconds*Speed%1200);
        public float CameraPhase => (float)(seconds%120)*(2*Mathf.PI/120);

        // Fit a full revolution, even when an outer planet swings toward the camera.
        // The support of the ecliptic disk on each frustum plane is R * length(xz).
        public float CameraDistance(Quaternion rotation,Vector3 pivot,float tangent,float aspect,Rect area)
        {
            float x=tangent*aspect;
            float left=FitPlane(rotation*new Vector3(-1/(x*(1-2*area.xMin)),0,-1),pivot);
            float right=FitPlane(rotation*new Vector3(1/(x*(2*area.xMax-1)),0,-1),pivot);
            float bottom=FitPlane(rotation*new Vector3(0,-1/(tangent*(1-2*area.yMin)),-1),pivot);
            float top=FitPlane(rotation*new Vector3(0,1/(tangent*(2*area.yMax-1)),-1),pivot);
            return Mathf.Max(Mathf.Max(left,right),Mathf.Max(bottom,top));
        }

        private float FitPlane(Vector3 plane,Vector3 pivot)
        {
            float radial=Mathf.Sqrt(plane.x*plane.x+plane.z*plane.z);
            float size=plane.magnitude,limit=0;
            for(int i=0;i<planets.Length;i++)
            {
                float radius=planets[i].ViewRadius*(i==5?2.3f:1.03f);
                limit=Mathf.Max(limit,radii[i]*radial+radius*size);
            }
            return limit-Vector3.Dot(plane,pivot);
        }

        public SolarFlight(Transform world,PlanetBody[] planets)
        {
            this.world=world; this.planets=planets;
            paths=new GameObject("Travelling orbits");
            paths.transform.SetParent(world,false); paths.SetActive(false);
            trail=new Material(Resources.Load<Shader>("FlightTrail"));
            lines=new LineRenderer[planets.Length];
            for(int i=0;i<planets.Length;i++)
            {
                Color hue=Color.Lerp(new Color(.64f,.86f,1),planets[i].Data.Accent,.27f);
                lines[i]=Path(planets[i].Data.name+" trajectory",Samples,hue,3.2f);
            }
            var axis=Path("Sun trajectory",2,new Color(1,.76f,.42f),3.2f);
            axis.SetPosition(0,Vector3.zero); axis.SetPosition(1,Vector3.down*460);
        }

        private LineRenderer Path(string name,int count,Color color,float width)
        {
            var line=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(paths.transform,false);
            line.useWorldSpace=false; line.positionCount=count; line.sharedMaterial=trail;
            line.startColor=line.endColor=color; line.widthMultiplier=width;
            line.textureMode=LineTextureMode.Stretch;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;
            return line;
        }

        public void SetActive(bool active)
        {
            if(Active==active) return;
            Active=active; seconds=0;
            paths.SetActive(active);
            for(int i=0;i<planets.Length;i++)
            {
                planets[i].transform.localScale=Vector3.one*(active?PlanetScale:1);
                if(!active) planets[i].transform.localPosition=SolarLayout.Position(i);
            }
            if(active) Advance(0);
            else world.position=Vector3.zero;
        }

        public void Advance(float delta)
        {
            if(!Active) return;
            seconds+=delta;
            // Rebase the entire moving frame together to keep even long runs precise.
            world.position=Vector3.up*Distance;
            for(int i=0;i<planets.Length;i++)
            {
                float phase=phases[i]*Mathf.Deg2Rad-(float)(seconds%periods[i])*(2*Mathf.PI/periods[i]);
                var current=new Vector3(Mathf.Cos(phase)*radii[i],0,Mathf.Sin(phase)*radii[i]);
                planets[i].transform.localPosition=current;
                if(!paths.activeSelf) continue;
                float step=(9+periods[i])/(Samples-1);
                float turn=step*2*Mathf.PI/periods[i];
                float c=Mathf.Cos(turn),s=Mathf.Sin(turn);
                for(int j=0;j<Samples;j++)
                {
                    samples[j]=current;
                    current=new Vector3(c*current.x-s*current.z,current.y-Speed*step,s*current.x+c*current.z);
                }
                lines[i].SetPositions(samples);
            }
        }

        public void SetVisibility(float visibility,int hover)
        {
            if(!Active) return;
            bool visible=visibility>.001f;
            if(paths.activeSelf!=visible)
            {
                paths.SetActive(visible);
                if(visible) Advance(0);
            }
            trail.SetFloat("_Opacity",visibility);
            for(int i=0;i<lines.Length;i++) lines[i].widthMultiplier=hover==i?5.5f:3.2f;
        }

        public void Dispose() { Object.Destroy(trail); }
    }
}
