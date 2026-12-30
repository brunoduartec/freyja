namespace Freyja.Prototype
{
    /// <summary>
    /// A parte de um sistema na partida guardada (spec 245): fatos que já valem e números, cada um pelo seu nome. Quem
    /// ganhar um estado novo escreve mais uma linha, sem mexer em <see cref="SavedGame"/>. Nome que falta vale falso ou zero.
    /// </summary>
    internal readonly struct SavedPage
    {
        private readonly SavedGame game;
        private readonly string owner;

        internal SavedPage(SavedGame game, string owner)
        {
            this.game = game;
            this.owner = owner + ".";
        }

        internal void Write(string name, bool fact)
        {
            if (fact) game.Facts.Add(owner + name);
        }

        internal void Write(string name, float number) => game.Numbers.Add(new SavedGame.Number { Name = owner + name, Value = number });

        internal bool Is(string name) => game.Facts.Contains(owner + name);

        internal float Number(string name, float missing = 0f)
        {
            string key = owner + name;
            int at = game.Numbers.FindIndex(number => number.Name == key);
            return at < 0 ? missing : game.Numbers[at].Value;
        }

        internal int Count(string name, int missing = 0) => (int)Number(name, missing);
    }
}
