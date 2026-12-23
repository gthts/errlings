using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Abbild eines Objekts aus der Ebene des Mitspielers in der eigenen Ebene (beim Blick durch seine Augen).
    /// Die Kopie folgt dem Original in jedem Bild; nur ihre Ausrichtung kann eine andere sein.
    /// </summary>
    public sealed class Mirror
    {
        private GameObject _copy;
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

        public Transform Copy => _copy != null && _copy.activeSelf ? _copy.transform : null;

        /// <param name="facing">Neue Ausrichtung; ohne Angabe wie beim Original.</param>
        public void Show(GameObject source, Transform parent, int layer, Quaternion? facing)
        {
            if (source == null) { Hide(); return; }
            if (_copy == null || !SameShape(source.transform, _copy.transform))
            {
                if (_copy != null) Object.Destroy(_copy);
                _copy = Object.Instantiate(source, parent);
                _copy.name = source.name;
                FloatingPanel.SetLayer(_copy, layer);
            }
            Follow(source.transform, _copy.transform);
            _copy.transform.SetPositionAndRotation(source.transform.position, facing ?? source.transform.rotation);
        }

        public void Hide()
        {
            if (_copy != null) _copy.SetActive(false);
        }

        private static bool SameShape(Transform a, Transform b)
        {
            if (a.name != b.name || a.childCount != b.childCount) return false;
            for (int i = 0; i < a.childCount; i++)
                if (!SameShape(a.GetChild(i), b.GetChild(i))) return false;
            return true;
        }

        private static void Follow(Transform source, Transform copy)
        {
            copy.gameObject.SetActive(source.gameObject.activeSelf);
            copy.localPosition = source.localPosition;
            copy.localRotation = source.localRotation;
            copy.localScale = source.localScale;
            var renderer = source.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                var target = copy.GetComponent<MeshRenderer>();
                target.sharedMaterial = renderer.sharedMaterial;
                renderer.GetPropertyBlock(Block);
                target.SetPropertyBlock(Block);
            }
            var mesh = source.GetComponent<MeshFilter>();
            if (mesh != null) copy.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            var text = source.GetComponent<TextMesh>();
            if (text != null) copy.GetComponent<TextMesh>().text = text.text;
            for (int i = 0; i < source.childCount; i++) Follow(source.GetChild(i), copy.GetChild(i));
        }
    }
}
