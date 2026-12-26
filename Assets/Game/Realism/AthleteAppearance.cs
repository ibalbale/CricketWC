using System.Collections.Generic;
using UnityEngine;

// Appearance is independent of the animation rig. A replacement must be
// authored against the exact existing bind pose; fail safely otherwise.
// Only replace uniform/skin on V11: gloves, bat, pads and all bones stay.
public static class AthleteAppearance
{
    public static bool Apply(GameObject instance, string resourcePath)
    {
        var asset=Resources.Load<GameObject>(resourcePath);
        if (asset==null) return false;
        var canonical=new Dictionary<string,Transform>();
        foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
        {
            if (!canonical.ContainsKey(t.name)) canonical.Add(t.name,t);
        }
        var existing=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var replacements=asset.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var plan=new List<System.Action>();
        foreach (SkinnedMeshRenderer candidate in replacements)
        {
            if (candidate.name!="Player_Skin" && candidate.name!="Player_Uniform") continue;
            SkinnedMeshRenderer original=System.Array.Find(existing,r=>r.name==candidate.name);
            if (original==null || candidate.sharedMesh==null || original.sharedMesh==null) return false;
            var oldBind=original.sharedMesh.bindposes;
            var newBind=candidate.sharedMesh.bindposes;
            if (candidate.bones.Length!=newBind.Length || original.bones.Length!=oldBind.Length) return false;
            var bindings=new Transform[candidate.bones.Length];
            for (int i=0;i<bindings.Length;i++)
            {
                Transform source=candidate.bones[i];
                if (source==null || !canonical.TryGetValue(source.name,out bindings[i])) return false;
                int j=System.Array.FindIndex(original.bones,b=>b!=null&&b.name==source.name);
                if (j<0 || !Near(oldBind[j],newBind[i])) return false;
            }
            Transform root=null;
            if (candidate.rootBone != null && !canonical.TryGetValue(candidate.rootBone.name,out root)) return false;
            var mesh=candidate.sharedMesh; var materials=candidate.sharedMaterials;
            var bounds=candidate.localBounds;
            plan.Add(()=>{ original.sharedMesh=mesh; original.bones=bindings;
                original.rootBone=root; original.sharedMaterials=materials; original.localBounds=bounds; });
        }
        if (plan.Count!=2)
        { Debug.LogWarning("Appearance override rejected: exact Player_Skin and Player_Uniform meshes required."); return false; }
        foreach (var apply in plan) apply();
        return true;
    }
    static bool Near(Matrix4x4 a,Matrix4x4 b)
    { for(int i=0;i<16;i++) if(Mathf.Abs(a[i]-b[i])>.002f) return false; return true; }
}
