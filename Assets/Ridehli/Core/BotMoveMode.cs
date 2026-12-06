namespace Ridehli.Core
{
    /// <summary>
    /// How loudly a bot walks. Sneaking is quiet enough that a soft knock and one wall hide it,
    /// walking is not; the intent carries the mode so Unity only has to slow the body down.
    /// </summary>
    public enum BotMoveMode
    {
        Sneak,
        Walk
    }
}
