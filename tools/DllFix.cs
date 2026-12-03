// Scan / fix Unity-4-era plugin DLLs for APIs that are missing or error-obsolete in Unity 2022.
// usage: DllFix scan <unityManagedDir> <dll...>
//        DllFix fix  <unityManagedDir> <in.dll> <out.dll>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class DllFix
{
    static readonly Dictionary<string, string> Shorthand = new Dictionary<string, string> {
        {"get_renderer","Renderer"},{"get_audio","AudioSource"},{"get_rigidbody2D","Rigidbody2D"},{"get_rigidbody","Rigidbody"},
        {"get_camera","Camera"},{"get_collider","Collider"},{"get_collider2D","Collider2D"},{"get_light","Light"},
        {"get_particleSystem","ParticleSystem"},{"get_animation","Animation"},{"get_hingeJoint","HingeJoint"}};

    static int Main(string[] a)
    {
        var res = new DefaultAssemblyResolver();
        res.AddSearchDirectory(a[1]);
        res.AddSearchDirectory(Path.Combine(a[1], "UnityEngine"));
        foreach (var d in a.Skip(2).Select(Path.GetDirectoryName).Distinct()) res.AddSearchDirectory(d);
        var rp = new ReaderParameters { AssemblyResolver = res };
        if (a[0] == "refs") { var mm = ModuleDefinition.ReadModule(a[2], rp); foreach (var r in mm.GetMemberReferences().Select(x => x.FullName).Distinct().OrderBy(x => x)) Console.WriteLine(r); return 0; }
        if (a[0] == "scan") { foreach (var f in a.Skip(2)) Scan(ModuleDefinition.ReadModule(f, rp), Path.GetFileName(f)); return 0; }
        var m = ModuleDefinition.ReadModule(a[2], rp);
        int n = Fix(m);
        m.Write(a[3]);
        Console.WriteLine($"rewrote {n} call sites -> {a[3]}");
        return 0;
    }

    static bool IsUnity(TypeReference t) => t.Namespace.StartsWith("UnityEngine") || (t.DeclaringType != null && IsUnity(t.DeclaringType));

    static void Scan(ModuleDefinition m, string name)
    {
        var seen = new HashSet<string>();
        foreach (var mr in m.GetMemberReferences())
        {
            if (mr.DeclaringType == null || !IsUnity(mr.DeclaringType.GetElementType())) continue;
            IMemberDefinition def = null;
            try { def = mr is MethodReference mm ? (IMemberDefinition)mm.Resolve() : ((FieldReference)mr).Resolve(); } catch { }
            string why = null;
            if (def == null) why = "MISSING";
            else
            {
                var ob = def.CustomAttributes.FirstOrDefault(c => c.AttributeType.Name == "ObsoleteAttribute");
                if (ob != null && ob.ConstructorArguments.Count > 1 && (bool)ob.ConstructorArguments[1].Value) why = "OBSOLETE-ERROR";
                // Removed-but-kept types (GUIText etc.) are marked on the type
                var tob = def.DeclaringType?.CustomAttributes.FirstOrDefault(c => c.AttributeType.Name == "ObsoleteAttribute");
                if (why == null && tob != null && tob.ConstructorArguments.Count > 1 && (bool)tob.ConstructorArguments[1].Value) why = "TYPE-OBSOLETE-ERROR";
            }
            if (why != null && seen.Add(mr.FullName)) Console.WriteLine($"{name}: {why}: {mr.FullName}");
        }
        foreach (var tr in m.GetTypeReferences())
        {
            if (!IsUnity(tr)) continue;
            TypeDefinition td = null; try { td = tr.Resolve(); } catch { }
            if (td == null && seen.Add(tr.FullName)) Console.WriteLine($"{name}: MISSING-TYPE: {tr.FullName}");
        }
    }

    static int Fix(ModuleDefinition m)
    {
        int n = 0;
        foreach (var t in m.GetTypes())
        foreach (var meth in t.Methods.Where(x => x.HasBody))
        foreach (var ins in meth.Body.Instructions)
        {
            if ((ins.OpCode != OpCodes.Call && ins.OpCode != OpCodes.Callvirt) || !(ins.Operand is MethodReference mr)) continue;
            if (mr.Name == "get_isWebPlayer" && mr.DeclaringType.Name == "Application") { ins.OpCode = OpCodes.Ldc_I4_0; ins.Operand = null; n++; continue; }
            if (!Shorthand.ContainsKey(mr.Name) || mr.HasParameters || !IsUnity(mr.DeclaringType)) continue;
            var decl = mr.DeclaringType; // Component or GameObject
            if (decl.Name != "Component" && decl.Name != "GameObject") continue;
            var gm = new MethodReference("GetComponent", m.TypeSystem.Void, decl) { HasThis = true };
            var gp = new GenericParameter("T", gm);
            gm.GenericParameters.Add(gp);
            gm.ReturnType = gp;
            var gi = new GenericInstanceMethod(gm);
            gi.GenericArguments.Add(mr.ReturnType); // e.g. UnityEngine.Renderer (already referenced)
            ins.OpCode = OpCodes.Callvirt;
            ins.Operand = m.ImportReference(gi);
            n++;
        }
        return n;
    }
}
