namespace Freyja.Prototype
{
    internal sealed class PoliceState
    {
        public bool Sleeping { get; private set; }
        public bool Present { get; private set; }
        /// <summary>A dupla já esteve na ilha e foi embora.</summary>
        public bool Gone { get; private set; }
        /// <summary>No terceiro dia, Nuno ou Lídia contou da volta do barco: eles esperam no píer.</summary>
        public bool Called { get; private set; }
        /// <summary>Vítor ou André contou do bote visto na costa oposta.</summary>
        public bool Tipped { get; private set; }

        internal void Capture(SavedPage page)
        {
            page.Write("presente", Present);
            page.Write("foi", Gone);
            page.Write("chamada", Called);
            page.Write("avisada", Tipped);
        }

        /// <summary>Lara e Breno só dormem a bordo na virada, quando nada é gravado.</summary>
        internal void Restore(SavedPage page)
        {
            Sleeping = false;
            Present = page.Is("presente");
            Gone = page.Is("foi");
            Called = page.Is("chamada");
            Tipped = page.Is("avisada");
        }

        public int Count(int dead) => 31 - dead + (Sleeping ? 0 : 2) + (Present ? 2 : 0);
        public void Sleep() => Sleeping = true;
        public void Reunite() => Sleeping = false;
        public void Land() => Present = true;
        public void Call() => Called = true;
        public void Dismiss() => Called = false;
        public void Tip() => Tipped = true;

        public void Leave()
        {
            Gone |= Present;
            Present = Called = false;
        }
    }
}
