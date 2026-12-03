#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Bakes the balanced starting pose of the throw clip into a still, arms-only carrying pose.
public static class RestaurantCarryAnimationSetup
{
    public static void Prepare()
    {
        string folder = RestaurantInteractionSetup.Root + "/Animations";
        ProjectAssetPaths.EnsureFolder(folder);
        var source = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Project/Shared/Characters/Animations/Clips/rig_throw.anim");
        if (source == null) throw new InvalidOperationException("The existing rig_throw clip is missing.");
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/CarryPose.anim");
        var bindings = AnimationUtility.GetCurveBindings(source).Where(binding => binding.type == typeof(Transform) && IsArmPath(binding.path)).ToArray();
        if (bindings.Length == 0) throw new InvalidOperationException("The carrying source has no arm curves.");
        bool createClip = clip == null;
        if (createClip) clip = new AnimationClip { name = "Carry Pose", frameRate = source.frameRate };
        clip.ClearCurves();
        foreach (var binding in bindings)
        {
            float value = AnimationUtility.GetEditorCurve(source, binding).Evaluate(0);
            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, 1, value));
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (createClip) AssetDatabase.CreateAsset(clip, folder + "/CarryPose.anim");
        else EditorUtility.SetDirty(clip);
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(folder + "/CarryArms.mask");
        if (mask == null)
        {
            mask = new AvatarMask { name = "Carry Arms" };
            for (int part = 0; part < (int)AvatarMaskBodyPart.LastBodyPart; part++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)part, false);
            string[] paths = AnimationUtility.GetCurveBindings(source).Select(binding => binding.path).Append(string.Empty).Distinct().OrderBy(path => path).ToArray();
            mask.transformCount = paths.Length;
            for (int index = 0; index < paths.Length; index++) { mask.SetTransformPath(index, paths[index]); mask.SetTransformActive(index, IsArmPath(paths[index])); }
            AssetDatabase.CreateAsset(mask, folder + "/CarryArms.mask");
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Project/Shared/Characters/Animations/Controllers/Player.controller");
        if (controller == null) throw new InvalidOperationException("Player.controller is missing.");
        if (controller.layers.Any(layer => layer.name == RestaurantCarryAnimation.LayerName)) return;
        controller.AddLayer(RestaurantCarryAnimation.LayerName);
        var layers = controller.layers; var carry = layers[layers.Length - 1];
        carry.avatarMask = mask; carry.defaultWeight = 0; carry.blendingMode = AnimatorLayerBlendingMode.Override;
        AnimatorState state = carry.stateMachine.AddState("Holding"); state.motion = clip; state.writeDefaultValues = false;
        carry.stateMachine.defaultState = state;
        controller.layers = layers; EditorUtility.SetDirty(controller);
    }
    private static bool IsArmPath(string path) => path.Split('/').Any(segment => segment.Contains("arm") || segment.Contains("hand") || segment.Contains("shoulder"));
}
#endif
