namespace Ridehli.Core
{
    /// <summary>
    /// Who is driving a seat right now: a person on a phone, or a seeded bot policy running in the
    /// host core. The seat itself never changes when this changes.
    /// </summary>
    public enum SeatController
    {
        Human,
        Bot
    }
}
