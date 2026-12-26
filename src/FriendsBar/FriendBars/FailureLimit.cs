namespace FriendsBar.FriendBars;

/// <summary>
/// Pauses after a failure and gives up when they keep coming, as they would after a game update.
/// A few separate ones during a long session don't add up.
/// </summary>
public sealed class FailureLimit
{
    private const int Most = 3;
    private const float RetryDelay = 5f;
    private const float ForgetAfter = 60f;

    private int count;
    private float last;

    public bool GaveUp => count >= Most;

    public bool Blocks(float now) => GaveUp || (count > 0 && now < last + RetryDelay);

    public void Add(float now)
    {
        count = count > 0 && now - last > ForgetAfter ? 1 : count + 1;
        last = now;
    }
}
