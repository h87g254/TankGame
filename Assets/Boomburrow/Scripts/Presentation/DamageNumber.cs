using UnityEngine;

namespace Boomburrow
{
    /// <summary>World-space damage popup.</summary>
    public sealed class DamageNumber : MonoBehaviour
    {
        private TextMesh _tm;
        private float _life;
        private Vector3 _vel;
        private float _scale = 0.55f;

        public static void Spawn(Vector2 pos, float amount, Color color, bool lethal = false)
        {
            var go = new GameObject("DamageNumber");
            go.transform.position = new Vector3(pos.x, pos.y, -1f);
            go.AddComponent<DamageNumber>().Init(amount, color, lethal);
        }

        private void Init(float amount, Color color, bool lethal)
        {
            _tm = gameObject.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                       ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            _tm.font = font;
            _tm.text = lethal ? "K.O." : "-" + Mathf.RoundToInt(amount);
            _tm.fontSize = 56;
            _tm.characterSize = 0.16f;
            _tm.anchor = TextAnchor.MiddleCenter;
            _tm.alignment = TextAlignment.Center;
            _tm.fontStyle = FontStyle.Bold;
            _tm.color = color;

            var mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = font.material;
                mr.sortingOrder = 60;
            }

            _vel = new Vector3(Random.Range(-0.5f, 0.5f), lethal ? 2.6f : 2.1f, 0f);
            _scale = lethal ? 1.25f : 1.0f;
            transform.localScale = Vector3.one * 0.2f;
        }

        private void Update()
        {
            _life += Time.deltaTime;

            transform.position += _vel * Time.deltaTime;
            _vel.y -= 3.4f * Time.deltaTime;

            // Pop in, then settle.
            float pop = Mathf.SmoothStep(0.1f, _scale, Mathf.Clamp01(_life * 6f));
            transform.localScale = Vector3.one * pop;

            if (_tm != null)
            {
                var c = _tm.color;
                c.a = Mathf.Clamp01(1.3f - _life * 1.1f);
                _tm.color = c;
            }

            if (_life > 1.25f) Destroy(gameObject);
        }
    }
}
