using UnityEngine;
using static UnityEngine.Mathf;

namespace Kage
{
    // One local breeze for the crown, the loose petals and the far clouds.
    // Petal Rain owns its much denser, luminous combat layers.
    public sealed class SakuraFall : MonoBehaviour
    {
        const int Count = 34;
        internal const float CloudPeriod = 16;
        static readonly int Breeze = Shader.PropertyToID("_Breeze");
        static readonly int BreezeTime = Shader.PropertyToID("_BreezeTime");
        static readonly Color Base = KMath.Hex("#ff779d"), Tip = KMath.Hex("#ffe5ec");
        readonly Vector4[] _samples = new Vector4[9];
        MaterialPropertyBlock _properties;
        MeshRenderer _tree;
        Transform _clouds;
        Ribbon _ink;
        float _time, _cloudTravel;

        internal static void Create(Transform layer, int order, MeshRenderer tree, Transform clouds)
        {
            var ink = new Ribbon("SakuraFall", layer, MeshKit.Alpha, order);
            var fall = ink.renderer.gameObject.AddComponent<SakuraFall>();
            fall._ink = ink;
            fall._tree = tree;
            fall._clouds = clouds;
            fall._properties = new MaterialPropertyBlock();
            fall._time = -2;
            fall.AdvanceWind(2); // Begin with the branches already under load.
            fall.Draw();
        }

        void OnDestroy() => MeshKit.DestroySafe(_ink?.mesh);
        void Update() => Tick(Time.deltaTime);

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            AdvanceWind(dt);
            Draw();
        }

        // Gusts travel left to right. Use the same field for branch loading
        // and for the horizontal distance a petal has travelled since release.
        static float Wind(float t) => .32f + .52f*Sin(1.54f*t) + .24f*Sin(3.71f*t+.8f);
        static float Travel(float t) => .32f*t - .52f/1.54f*Cos(1.54f*t) - .24f/3.71f*Cos(3.71f*t+.8f);
        const float DelayPerMetre = .22f;

        void AdvanceWind(float dt)
        {
            // Semi-implicit damped springs, one per metre across the canopy.
            // x = deflection, y = velocity, z = local wind speed.
            int steps = CeilToInt(dt*60);
            float h = dt/steps;
            for (int j=0; j<steps; j++)
            {
                float time = _time+(j+1)*h;
                for (int i=0; i<_samples.Length; i++)
                {
                    ref var s = ref _samples[i];
                    s.z = Wind(time - (i-4)*DelayPerMetre);
                    s.y += h*(36f*(.102f*s.z-s.x) - 6.5f*s.y);
                    s.x += h*s.y;
                }
                _cloudTravel += h*(.044f+.032f*_samples[4].z);
            }
            _time += dt;
            _cloudTravel = Repeat(_cloudTravel, CloudPeriod);
            _clouds.localPosition = Vector3.right*_cloudTravel;
            _properties.SetVectorArray(Breeze, _samples);
            _properties.SetFloat(BreezeTime, _time);
            _tree.SetPropertyBlock(_properties);
        }

        void Draw()
        {
            _ink.Begin();
            for (int i=0;i<Count;i++)
            {
                float depth = KMath.Hash(410+i);
                float lifetime = 6.4f-2.1f*depth;
                float age = _time/lifetime + (i+.5f)/Count;
                float t = Repeat(age,1);
                // Stagger detachments across the canopy from the very first frame.
                // Vary the point and wind on each return, changing only while faded.
                int seed = i + Count*FloorToInt(age);
                float x = (Repeat(i*.618034f,1)-.5f)*7 + .46f*(KMath.Hash(seed)-.5f);
                float y = 3.21f-.23f*Abs(x)+.34f*(KMath.Hash(seed+154)-.5f);
                float local = _time-x*DelayPerMetre;
                float swing = 6.28f*KMath.Hash(seed+99) + t*11 + .42f*Wind(local);
                float drift = (Travel(local)-Travel(local-t*lifetime))*(.55f+.31f*depth);
                var p = new Vector2(x + drift + .17f*Sin(swing),
                    .12f + (y-.12f)*(1-t) + .049f*Sin(2*swing));
                float alpha = (.53f+.44f*depth)*Clamp01(t*10)*Clamp01((1-t)*12);
                float a = 1.7f*Sin(swing)+i+t*3.8f;
                Vector2 d = new Vector2(Cos(a),Sin(a))*(.023f+.034f*depth);
                float turn = Sin(swing*1.46f+i);
                Vector2 w = Vector2.Perpendicular(d)*(.14f+.55f*Abs(turn));
                Vector2 fold = w*(.3f*turn);
                Color root = Base.WithA(alpha), tip = Tip.WithA(alpha);
                Color body = Color.Lerp(root,tip,.67f);
                // Two curved halves meet along a crease and split at the tip.
                for (int side=-1;side<=1;side+=2)
                {
                    Vector2 edge = w*side;
                    _ink.Break();
                    _ink.Add(p-d,p-d,root,root);
                    _ink.Add(p-.36f*d+fold,p-.35f*d+.68f*edge,body,root);
                    _ink.Add(p+.28f*d+fold,p+.29f*d+edge,tip,body);
                    _ink.Add(p+.69f*d,p+.79f*d+.84f*edge,body,tip);
                    _ink.Add(p+.72f*d,p+d+.45f*edge,body,tip);
                }
            }
            _ink.End();
        }
    }
}
