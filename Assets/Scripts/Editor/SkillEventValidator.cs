using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Checks every animation clip in the project: any OnSkillAnimEvent keyframe whose name is not
/// a SkillEvents constant is reported, so a typo in a clip can't silently skip a skill step.
/// Run from Tools > Decked-Out > Validate Skill Events.
/// </summary>
public static class SkillEventValidator
{
    const string SkillEventMethod = "OnSkillAnimEvent";

    [MenuItem("Tools/Decked-Out/Validate Skill Events")]
    public static void Validate()
    {
        HashSet<string> known = new (SkillEvents.All);
        int problems = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
            {
                foreach (AnimationEvent animationEvent in AnimationUtility.GetAnimationEvents(clip))
                {
                    if (animationEvent.functionName != SkillEventMethod) continue;
                    if (known.Contains(animationEvent.stringParameter)) continue;

                    problems++;
                    Debug.LogError($"{clip.name} at {animationEvent.time:0.00}s: skill event \"{animationEvent.stringParameter}\" is not in SkillEvents.", clip);
                }
            }
        }

        if (problems == 0) Debug.Log("Skill events: every clip uses known SkillEvents names.");
    }
}
