using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace InkDuel
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class Prototype : MonoBehaviour
    {
        [SerializeField] Material artwork;
        Camera lens;
        GameObject drawing;
        Brush brush;
        Stage stage;
        Duel duel;
        bool hints;
        float remainder, aspect;

        void OnEnable()
        {
            if (!artwork) return;
            lens = GetComponent<Camera>();
            brush = new Brush(artwork);
            drawing = new GameObject("Winter grove and fighters",typeof(MeshFilter),typeof(MeshRenderer))
                { hideFlags = HideFlags.HideAndDontSave };
            drawing.GetComponent<MeshFilter>().sharedMesh = brush.Mesh;
            var renderer = drawing.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = brush.Paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Restart();
        }

        void Restart()
        {
            duel = new Duel();
            stage = new Stage(brush);
            remainder = 0;
            hints = false;
            aspect = lens.aspect;
            stage.Render(duel,lens,1,hints);
        }

        void OnDisable()
        {
            if (brush == null) return;
            Release(drawing);
            Release(brush.Mesh);
            Release(brush.Paint);
            brush = null;
        }

        static void Release(Object target)
        {
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        void Update()
        {
            if (brush == null) return;
            if (!Application.IsPlaying(gameObject))
            {
                if (!Mathf.Approximately(lens.aspect,aspect)) Restart();
                return;
            }

            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k?.rKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
                Restart();
            if (k?.f1Key.wasPressedThisFrame == true) hints = !hints;
            Command c = default;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) c.Axis--;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) c.Axis++;
                c.Walk = k.leftCtrlKey.isPressed;
                c.Jump = k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
                c.Attack = k.jKey.isPressed || k.jKey.wasPressedThisFrame;
                c.Block = k.kKey.isPressed;
                c.Dodge = k.spaceKey.wasPressedThisFrame || k.leftShiftKey.wasPressedThisFrame;
            }
            if (pad != null)
            {
                float x = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(x) > .2f) c.Axis = x;
                if (pad.dpad.left.isPressed) c.Axis = -1;
                if (pad.dpad.right.isPressed) c.Axis = 1;
                c.Jump |= pad.buttonSouth.wasPressedThisFrame;
                c.Attack |= pad.buttonWest.isPressed;
                c.Block |= pad.leftShoulder.isPressed;
                c.Dodge |= pad.buttonEast.wasPressedThisFrame;
            }
            duel.Buffer(c);
            remainder += Mathf.Min(Time.deltaTime,.1f)*30;
            while (remainder >= Duel.Step)
            {
                duel.Tick(c);
                remainder -= Duel.Step;
            }
            stage.Render(duel,lens,Time.deltaTime,hints);
        }
    }
}
