using UnityEngine;

namespace TrashRoyale.Match
{
    /// <summary>Flags sway, spectators hop.</summary>
    public class Waver : MonoBehaviour
    {
        public float Jump;
        float _phase;
        Vector3 _home;

        void Start()
        {
            _home = transform.localPosition;
            _phase = Random.Range(0f, 6.28f);
        }

        void Update()
        {
            float t = Time.time + _phase;
            if (Jump > 0f) transform.localPosition = _home + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 4f)) * Jump);
            else transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 2.6f) * 22f, 0f);
        }
    }

    /// <summary>Flames and signs that never sit still.</summary>
    public class Flicker : MonoBehaviour
    {
        public float Amount = 0.25f;
        Vector3 _scale;
        float _phase;

        void Start()
        {
            _scale = transform.localScale;
            _phase = Random.Range(0f, 100f);
        }

        void Update()
        {
            float k = 1f + (Mathf.PerlinNoise(_phase, Time.time * 7f) - 0.5f) * 2f * Amount;
            transform.localScale = new Vector3(_scale.x, _scale.y * k, _scale.z);
        }
    }

    /// <summary>Snow, embers, petals and friends drifting over the arena.</summary>
    public class AmbientMotes : MonoBehaviour
    {
        const int Count = 45;
        Weather _kind;
        readonly Transform[] _motes = new Transform[Count];
        readonly Vector3[] _home = new Vector3[Count];
        readonly float[] _phase = new float[Count];

        public static void Create(Transform parent, Weather kind)
        {
            var go = new GameObject("Weather");
            go.transform.SetParent(parent, false);
            go.AddComponent<AmbientMotes>().Init(kind);
        }

        void Init(Weather kind)
        {
            _kind = kind;
            Color a, b;
            Vector3 size;
            switch (kind)
            {
                case Weather.Flies: a = b = new Color(0.1f, 0.1f, 0.08f); size = new Vector3(0.09f, 0.05f, 0.07f); break;
                case Weather.Dust: a = b = new Color(1f, 0.93f, 0.72f); size = new Vector3(0.07f, 0.04f, 0.07f); break;
                case Weather.Embers: a = new Color(1f, 0.5f, 0.1f); b = new Color(1f, 0.85f, 0.3f); size = Vector3.one * 0.09f; break;
                case Weather.Leaves: a = new Color(0.9f, 0.55f, 0.15f); b = new Color(0.5f, 0.7f, 0.2f); size = new Vector3(0.18f, 0.02f, 0.11f); break;
                case Weather.Snow: a = b = Color.white; size = Vector3.one * 0.1f; break;
                case Weather.Petals: a = new Color(1f, 0.65f, 0.8f); b = new Color(1f, 0.92f, 0.95f); size = new Vector3(0.14f, 0.02f, 0.1f); break;
                default: a = new Color(0.75f, 0.97f, 1f); b = new Color(1f, 0.75f, 1f); size = Vector3.one * 0.08f; break;
            }
            var matA = TrashRoyale.Util.SafeShader.NewUnlitColorMaterial(a);
            var matB = TrashRoyale.Util.SafeShader.NewUnlitColorMaterial(b);
            for (int i = 0; i < Count; i++)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(transform, false);
                m.transform.localScale = size * Random.Range(0.7f, 1.3f);
                m.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? matA : matB;
                _motes[i] = m.transform;
                _home[i] = new Vector3(Random.Range(-7f, 7f), Random.Range(0.2f, 4f), Random.Range(-8f, 12f));
                _phase[i] = Random.Range(0f, 100f);
                m.transform.localPosition = _home[i];
            }
        }

        void Update()
        {
            for (int i = 0; i < Count; i++)
            {
                float t = Time.time + _phase[i];
                var p = _home[i];
                switch (_kind)
                {
                    case Weather.Flies:
                        // Flies hover near the edges, where the rubbish is.
                        p.x = (i % 2 == 0 ? -5.4f : 5.4f) + Mathf.Sin(t * 3f + i) * 0.7f;
                        p.y = 0.8f + Mathf.Sin(t * 5f) * 0.3f;
                        p.z += Mathf.Cos(t * 2.3f) * 0.8f;
                        break;
                    case Weather.Embers:
                        p.y = Mathf.Repeat(_home[i].y + t * 0.8f, 4f);
                        p.x += Mathf.Sin(t * 2f) * 0.3f;
                        break;
                    case Weather.Snow:
                    case Weather.Leaves:
                    case Weather.Petals:
                        p.y = Mathf.Repeat(_home[i].y - t * (_kind == Weather.Snow ? 0.8f : 0.55f), 4f);
                        p.x += Mathf.Sin(t * 1.4f) * 0.6f;
                        _motes[i].localRotation = Quaternion.Euler(t * 90f, t * 60f, 0f);
                        break;
                    case Weather.Dust:
                        p.x = Mathf.Repeat(_home[i].x + t * 0.9f + 7f, 14f) - 7f;
                        p.y = _home[i].y * 0.35f;
                        break;
                    default:
                        p.y += Mathf.Sin(t) * 0.4f;
                        _motes[i].gameObject.SetActive(Mathf.Sin(t * 2.2f) > -0.2f);
                        break;
                }
                _motes[i].localPosition = p;
            }
        }
    }
}
