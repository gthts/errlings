using Errlings.Sim;

namespace Errlings.Logic
{
    /// <summary>
    /// Wie lange schon auf denselben Errling bzw. dasselbe Haus gezeigt wird. Kurze Aussetzer (Errling läuft
    /// weiter, Hand zittert) unterbrechen die Zählung nicht. Je Bild: <see cref="Begin"/>, dann ggf.
    /// <c>Point</c>, dann <see cref="Count"/>.
    /// </summary>
    public sealed class LookTracker
    {
        private const float Forgive = 0.6f;
        private int _errling, _errlingBefore;
        private Building _house, _houseBefore;
        private float _errlingGap, _houseGap;

        public float ErrlingSeconds { get; private set; }
        public Building Building { get; private set; }
        public float BuildingSeconds { get; private set; }

        public void Begin()
        {
            _errlingBefore = _errling;
            _houseBefore = _house;
            _errling = 0;
            _house = null;
        }

        public void Point(int errling) => _errling = errling;
        public void Point(Building building) => _house = building;

        public void Clear()
        {
            ErrlingSeconds = BuildingSeconds = 0;
            Building = null;
        }

        public void Count(float dt)
        {
            if (_errling != 0)
            {
                if (_errlingBefore != 0 && _errlingBefore != _errling) ErrlingSeconds = 0;
                ErrlingSeconds += dt;
                _errlingGap = 0;
            }
            else if ((_errlingGap += dt) > Forgive) ErrlingSeconds = 0;
            else _errling = _errlingBefore;

            if (_house != null)
            {
                if (_house != Building) BuildingSeconds = 0;
                Building = _house;
                BuildingSeconds += dt;
                _houseGap = 0;
            }
            else if ((_houseGap += dt) > Forgive) { BuildingSeconds = 0; Building = null; }
        }
    }
}
