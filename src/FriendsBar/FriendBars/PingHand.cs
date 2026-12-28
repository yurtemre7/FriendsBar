using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>
/// A copy of the game's ping, the hand that taps on the surface. The game removes its own after two
/// seconds. The copy exists only on this screen, makes no sound and doesn't move the friend's arm.
/// </summary>
internal sealed class PingHand : MonoBehaviour
{
    private static readonly int PingId = Shader.PropertyToID("_PointPing");

    private PointPing original = null!;
    private Material material = null!;
    private Vector3 normal;
    private Vector3 pointing;

    /// <param name="character">Whose hand it is.</param>
    /// <param name="normal">Where the surface faces.</param>
    /// <param name="pointing">From the friend to the spot.</param>
    internal static PingHand Create(Character character, Vector3 point, Vector3 normal, Vector3 pointing)
    {
        GameObject copy = Instantiate(
            character.GetComponent<PointPinger>().pointPrefab, point, Quaternion.LookRotation(pointing));
        copy.name = "FriendsBar ping hand";
        PingHand hand = copy.AddComponent<PingHand>();
        hand.original = copy.GetComponent<PointPing>();
        // Before its first frame, so it never plays its sound or makes the friend point.
        hand.original.enabled = false;
        hand.material = Instantiate(character.refs.mainRenderer.sharedMaterial);
        hand.material.SetFloat(PingId, 1f);
        hand.original.renderer.material = hand.material;
        hand.normal = normal;
        hand.pointing = pointing;
        return hand;
    }

    /// <summary>Keeps its size on the screen and turns it to stay visible, as the game does.</summary>
    internal void Face(Camera camera)
    {
        Vector3 way = transform.position - camera.transform.position;
        float seen = 2f * way.magnitude * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        Vector2 limits = original.minMaxScale;
        transform.localScale = Vector3.one * (Mathf.Clamp(seen, limits.x, limits.y) * original.sizeOfFrustum);

        Vector3 facing = Vector3.Lerp(-normal, pointing, Vector3.Angle(pointing, way) / original.angleThing);
        facing = Vector3.Lerp(Vector3.down, facing, Vector3.Angle(facing, way) / original.angleThing);
        transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
    }

    private void OnDestroy() => Destroy(material);
}
