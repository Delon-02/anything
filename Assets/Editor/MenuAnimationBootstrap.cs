using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;

public static class MenuAnimationBootstrap
{
    private const string Art = "Assets/Art/MainMenu/Animation";
    private const string Anim = "Assets/Animations";

    [MenuItem("The Little Matcha Bakery/Generate Animation Controllers")]
    public static void Generate()
    {
        Directory.CreateDirectory(Anim);
        CreateSpriteLoop("Fountain", Art + "/Fountain", "Fountain_Frame_", 4, 0.18f);
        CreateSpriteLoop("LeafCluster", Art + "/Leaves", "LeafCluster_Frame_", 4, 0.42f);
        CreateFloatLoop("WindowGlow", "alpha", 0.55f, 0.85f, 2.4f);
        CreateFloatLoop("CloudDrift", "x", -10f, 10f, 22f);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Animator Controller dan Animation Clip berhasil dibuat di Assets/Animations.");
    }

    private static void CreateSpriteLoop(string name, string folder, string prefix, int count, float frameTime)
    {
        AnimationClip clip = new AnimationClip { frameRate = 12f };
        ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[count + 1];
        for (int i = 0; i <= count; i++)
        {
            int index = i % count + 1;
            string path = folder + "/" + prefix + index.ToString("00") + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) continue;
            keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = sprite };
        }
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
        "",
        typeof(SpriteRenderer),
        "m_Sprite"
        );

    AnimationUtility.SetObjectReferenceCurve(
        clip,
        binding,
        keys
        );
        clip.wrapMode = WrapMode.Loop;
        string clipPath = Anim + "/" + name + ".anim";
        AssetDatabase.CreateAsset(clip, clipPath);
        CreateController(name, clip);
    }

    private static void CreateFloatLoop(string name, string property, float min, float max, float duration)
    {
        AnimationClip clip = new AnimationClip { frameRate = 30f };
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, min), new Keyframe(duration * 0.5f, max), new Keyframe(duration, min));
        string binding = property == "alpha" ? "m_Color.a" : "m_AnchoredPosition.x";
        System.Type type = property == "alpha" ? typeof(UnityEngine.UI.Image) : typeof(RectTransform);
        clip.SetCurve("", type, binding, curve);
        clip.wrapMode = WrapMode.Loop;
        string clipPath = Anim + "/" + name + ".anim";
        AssetDatabase.CreateAsset(clip, clipPath);
        CreateController(name, clip);
    }

    private static void CreateController(string name, AnimationClip clip)
    {
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Anim + "/" + name + ".controller");
        AnimatorState state = controller.layers[0].stateMachine.AddState(name + "_Loop");
        state.motion = clip;
        controller.layers[0].stateMachine.defaultState = state;
    }
}
