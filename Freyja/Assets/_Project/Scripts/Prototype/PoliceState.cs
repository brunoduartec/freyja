namespace Freyja.Prototype
{
    internal sealed class PoliceState
    {
        public bool Sleeping { get; private set; }
        public bool Present { get; private set; }
        public int Count(int dead) => 31 - dead + (Sleeping ? 0 : 2) + (Present ? 2 : 0);
        public void Sleep() => Sleeping = true;
        public void Reunite() => Sleeping = false;
        public void Land() => Present = true;
        public void Leave() => Present = false;
    }
}
