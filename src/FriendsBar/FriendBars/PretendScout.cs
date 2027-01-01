using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Zorro.Core;
using Object = UnityEngine.Object;

namespace FriendsBar.FriendBars;

/// <summary>
/// The body of a pretend friend: a copy of your own scout in other clothes. Only what draws and animates it
/// is copied, so nothing can touch it, and nobody else sees it.
/// </summary>
internal sealed class PretendScout
{
    private static readonly int SkinColor = Shader.PropertyToID("_SkinColor");
    private static readonly int MainTexture = Shader.PropertyToID("_MainTex");
    private static readonly int Ghost = Shader.PropertyToID("_VertexGhost");
    private static readonly int Spin = Shader.PropertyToID("_Spin");

    // From the ankles to the soles.
    private const float SoleHeight = 0.12f;
    private const float LyingHeight = 0.22f;
    private const float WallGap = 0.3f;

    private readonly GameObject root;
    private readonly Animator animator;
    private readonly Transform hip;
    private readonly Transform head;
    private readonly Transform[] feet;
    private readonly Renderer[] eyes;
    private readonly Texture eyesOpen;
    private readonly Texture eyesOut;
    private readonly List<Material> materials;

    private PretendPose? pose;

    private PretendScout(
        GameObject root, Animator animator, Transform hip, Transform head, Transform[] feet, Renderer[] eyes,
        Texture eyesOpen, Texture eyesOut, List<Material> materials)
    {
        this.root = root;
        this.animator = animator;
        this.hip = hip;
        this.head = head;
        this.feet = feet;
        this.eyes = eyes;
        this.eyesOpen = eyesOpen;
        this.eyesOut = eyesOut;
        this.materials = materials;
    }

    internal bool Gone => root == null;

    internal Vector3 Center => hip.position + Vector3.up * 0.3f;

    internal Vector3 Hip => hip.position;

    internal Vector3 AboveHead => head.position + Vector3.up * 0.8f;

    /// <param name="index">Gives each friend their own look.</param>
    internal static PretendScout Create(Character player, int index)
    {
        Transform source = player.refs.rigCreator.transform;
        CustomizationRefs look = player.refs.customization.refs;
        // Nothing on the copy may wake up before everything but the looks is gone.
        var root = new GameObject("FriendsBar pretend friend");
        root.SetActive(false);
        try
        {
            return Build(root, Object.Instantiate(source, root.transform), source, look, player, index);
        }
        catch
        {
            Object.Destroy(root);
            throw;
        }
    }

    private static PretendScout Build(
        GameObject root, Transform copy, Transform source, CustomizationRefs look, Character player, int index)
    {
        // The same order in both, so a part of the player leads to the same part of the copy.
        Dictionary<Renderer, Renderer> parts = source.GetComponentsInChildren<Renderer>(true)
            .Zip(copy.GetComponentsInChildren<Renderer>(true), (from, to) => (from, to))
            .ToDictionary(pair => pair.from, pair => pair.to);
        Dictionary<BodypartType, Transform> bones = copy.GetComponentsInChildren<Bodypart>(true)
            .GroupBy(part => part.partType).ToDictionary(group => group.Key, group => group.First().transform);

        Strip(copy);
        // Smoke and steam went too.
        foreach (Renderer gone in parts.Where(pair => pair.Value == null).Select(pair => pair.Key).ToList())
        {
            parts.Remove(gone);
        }
        HideShadowBody(parts, look);
        (Renderer[] eyes, Texture eyesOpen) = Dress(parts, look, index);

        List<Material> materials = [];
        foreach (Renderer part in parts.Values)
        {
            // Your own body is see-through while you look out of it. These are copies of its materials.
            foreach (Material material in part.materials)
            {
                material.SetFloat(Ghost, 0f);
                materials.Add(material);
            }
        }
        foreach (SkinnedMeshRenderer skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skin.updateWhenOffscreen = true;
        }

        Animator animator = copy.GetComponent<Animator>();
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.runtimeAnimatorController = player.refs.animations.defaultController;
        copy.localPosition = Vector3.zero;
        copy.localRotation = Quaternion.identity;
        root.SetActive(true);

        return new PretendScout(
            root, animator, bones[BodypartType.Hip], bones[BodypartType.Head],
            [bones[BodypartType.Foot_L], bones[BodypartType.Foot_R]], eyes, eyesOpen,
            player.refs.customization.passedOutEyes, materials);
    }

    /// <summary>Removes everything that isn't for drawing or animating.</summary>
    private static void Strip(Transform copy)
    {
        // Some parts need others, so the ones that need them go first.
        for (int round = 0; round < 6; round++)
        {
            List<Component> rest = copy.GetComponentsInChildren<Component>(true)
                .Where(part => part is not (null or Transform or Animator or SkinnedMeshRenderer
                    or MeshRenderer or MeshFilter))
                .OrderBy(part => part is Joint ? 0 : part is MonoBehaviour ? 1 : 2)
                .ToList();
            if (rest.Count == 0)
            {
                return;
            }
            foreach (Component part in rest.Where(part => part != null && !IsNeeded(part)))
            {
                Object.DestroyImmediate(part);
            }
        }
        throw new InvalidOperationException("The copied scout still has parts that could act in the game");
    }

    private static bool IsNeeded(Component part) => part.GetComponents<Component>().Any(other =>
        other != null && other != part
        && other.GetType().GetCustomAttributes(typeof(RequireComponent), inherit: true)
            .Cast<RequireComponent>()
            .SelectMany(need => new[] { need.m_Type0, need.m_Type1, need.m_Type2 })
            .Any(type => type != null && type.IsInstanceOfType(part)));

    /// <summary>The game draws a second body for the shadow while you look out of the first.</summary>
    private static void HideShadowBody(Dictionary<Renderer, Renderer> parts, CustomizationRefs look)
    {
        Renderer?[] shadows =
        [
            look.mainRendererShadow, look.skirtShadow, look.shortsShadow, look.headShadow,
            look.hatShadowMeshFilter != null ? look.hatShadowMeshFilter.GetComponent<Renderer>() : null,
        ];
        foreach (Renderer? shadow in shadows)
        {
            if (shadow != null && parts.TryGetValue(shadow, out Renderer copy))
            {
                copy.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>The same steps as the game's own, with clothes from its wardrobe.</summary>
    private static (Renderer[] Eyes, Texture Open) Dress(
        Dictionary<Renderer, Renderer> parts, CustomizationRefs look, int index)
    {
        Customization wardrobe = Singleton<Customization>.Instance;
        Color skin = SkinOf(index);
        foreach (Renderer part in look.PlayerRenderers.Concat(look.EyeRenderers))
        {
            parts[part].material.SetColor(SkinColor, skin);
        }

        CustomizationOption fit = Pick(wardrobe.fits, 3 + index * 4);
        var body = (SkinnedMeshRenderer)parts[look.mainRenderer];
        body.sharedMesh = fit.fitMesh;
        body.SetSharedMaterials([body.materials[0], fit.fitMaterial, fit.fitMaterialShoes]);
        parts[look.skirt].gameObject.SetActive(!fit.noPants && fit.isSkirt);
        parts[look.shorts].gameObject.SetActive(!fit.noPants && !fit.isSkirt);
        parts[look.skirt].sharedMaterial = fit.fitPantsMaterial;
        parts[look.shorts].sharedMaterial = fit.fitPantsMaterial;

        int hat = fit.overrideHat ? fit.overrideHatIndex : (index * 3) % look.playerHats.Length;
        for (int i = 0; i < look.playerHats.Length; i++)
        {
            parts[look.playerHats[i]].gameObject.SetActive(i == hat);
        }
        parts[look.playerHats[0]].material = fit.fitHatMaterial;
        parts[look.playerHats[1]].material = fit.fitHatMaterial;

        Renderer[] eyes = look.EyeRenderers.Select(eye => parts[eye]).ToArray();
        Texture open = Pick(wardrobe.eyes, index * 2).texture;
        foreach (Renderer eye in eyes)
        {
            eye.material.SetTexture(MainTexture, open);
            eye.material.SetInt(Spin, 0);
        }
        parts[look.mouthRenderer].material.SetTexture(MainTexture, Pick(wardrobe.mouths, index * 2).texture);
        parts[look.accessoryRenderer].enabled = false;
        if (look.thirdEye != null && look.thirdEye.TryGetComponent(out Renderer third)
            && parts.TryGetValue(third, out Renderer copy))
        {
            copy.gameObject.SetActive(false);
        }
        return (eyes, open);
    }

    internal static Color SkinOf(int index) => Pick(Singleton<Customization>.Instance.skins, 1 + index * 3).color;

    private static CustomizationOption Pick(CustomizationOption[] options, int index) =>
        options[index % options.Length];

    /// <summary>Moves the scout. Call it each frame, after the animation.</summary>
    /// <param name="spot">Where they stand, lie or hold on.</param>
    /// <param name="facing">The direction they look, level.</param>
    internal void Stand(PretendPose next, Vector3 spot, Vector3 facing)
    {
        if (pose != next)
        {
            SetPose(next);
        }

        Quaternion level = Quaternion.LookRotation(facing, Vector3.up);
        root.transform.rotation = next switch
        {
            // On the back, with the head where they looked.
            PretendPose.Lying => Quaternion.LookRotation(Vector3.up, -facing),
            PretendPose.Carried => level * Quaternion.Euler(20f, 0f, 0f),
            _ => level,
        };

        // The animation decides where the hip is within the body, so the body is moved to fit.
        Vector3 wanted = next switch
        {
            PretendPose.Lying => spot + Vector3.up * LyingHeight,
            PretendPose.Climbing => spot - facing * WallGap,
            PretendPose.Carried => spot - facing * 0.55f + Vector3.up * 0.35f,
            _ => spot + Vector3.up * (hip.position.y - feet.Min(foot => foot.position.y) + SoleHeight),
        };
        root.transform.position += wanted - hip.position;
    }

    private void SetPose(PretendPose next)
    {
        pose = next;
        bool isOut = next is PretendPose.Lying or PretendPose.Carried;
        animator.SetBool("Climb Surface", next == PretendPose.Climbing);
        animator.SetBool("Is Grounded", next is not (PretendPose.Climbing or PretendPose.Falling));
        animator.SetFloat("Input Y", next is PretendPose.Walking or PretendPose.Climbing ? 1f : 0f);
        animator.SetFloat("Since Grounded", next == PretendPose.Falling ? 1f : 0f);
        animator.SetFloat("Velocity Y", next == PretendPose.Falling ? -15f : 0f);
        animator.speed = isOut ? 0.1f : next == PretendPose.Climbing ? 0.5f : 1f;
        foreach (Renderer eye in eyes)
        {
            eye.material.SetTexture(MainTexture, isOut ? eyesOut : eyesOpen);
            eye.material.SetInt(Spin, isOut ? 1 : 0);
        }
    }

    internal void Remove()
    {
        materials.ForEach(Object.Destroy);
        Object.Destroy(root);
    }
}
