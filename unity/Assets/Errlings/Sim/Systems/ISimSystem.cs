namespace Errlings.Sim
{
    /// <summary>
    /// Eine Regel, die die ganze Welt im Takt fortschreibt. Neue Regeln werden in <see cref="Simulation"/> nur
    /// eingereiht; die Reihenfolge gehört zum Verhalten.
    /// </summary>
    public interface ISimSystem
    {
        void Tick(Simulation sim, float dt);
    }
}
