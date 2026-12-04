using UnityEngine;

namespace TrashRoyale.Combat
{
    /// <summary>
    /// Gives static models some life: drop-in on deploy, breathing, a hopping
    /// walk and a lunge when attacking. Only moves the "Body" child, so the
    /// gameplay transform, HP bar and aim point stay where they are.
    /// </summary>
    public class LifeAnimator : MonoBehaviour
    {
        const float DropTime = 0.28f;
        const float DropHeight = 3f;

        Transform _body;
        Damageable _owner;
        bool _building, _air, _landed;
        float _deploy, _age, _walk, _strike = 1f, _phase;
        Vector3 _last;

        /// <summary>Moves the model's children under a new "Body" node.</summary>
        public static LifeAnimator Attach(GameObject unit, bool building, bool air)
        {
            var body = new GameObject("Body").transform;
            var children = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < unit.transform.childCount; i++) children.Add(unit.transform.GetChild(i));
            body.SetParent(unit.transform, false);
            foreach (var c in children) c.SetParent(body, false);
            var anim = unit.AddComponent<LifeAnimator>();
            anim._body = body;
            anim._building = building;
            anim._air = air;
            return anim;
        }

        public void Begin(Damageable owner, float deployTime)
        {
            _owner = owner;
            _deploy = deployTime;
            _phase = Random.Range(0f, 6.28f);
            _last = transform.position;
            if (_body != null) _body.localPosition = Vector3.up * DropHeight;
        }

        public void Strike() => _strike = 0f;

        void LateUpdate()
        {
            if (_body == null || _owner == null) return;
            float dt = Time.deltaTime;
            _age += dt;

            var moved = transform.position - _last;
            _last = transform.position;
            moved.y = 0f;

            Vector3 pos = Vector3.zero, scale = Vector3.one;
            var rot = Quaternion.identity;

            if (_age < DropTime)
            {
                float k = _age / DropTime;
                pos.y = DropHeight * (1f - k * k);
                scale = new Vector3(0.9f, 1.12f, 0.9f);
            }
            else
            {
                if (!_landed)
                {
                    _landed = true;
                    FxFactory.SpawnPoof(transform.position + Vector3.up * 0.15f);
                }
                float squash = Mathf.Clamp01(1f - (_age - DropTime) / 0.18f);
                scale = new Vector3(1f + 0.22f * squash, 1f - 0.24f * squash, 1f + 0.22f * squash);

                bool alive = _age >= _deploy && _owner.stunRemaining <= 0f;
                if (alive)
                {
                    // A little "I'm awake" hop right after the clock runs out.
                    float wake = (_age - _deploy) / 0.25f;
                    if (wake < 1f) pos.y += Mathf.Sin(wake * Mathf.PI) * (_building ? 0.08f : 0.28f);

                    bool walking = !_building && moved.sqrMagnitude > 0.000001f;
                    _walk = Mathf.MoveTowards(_walk, walking ? 1f : 0f, dt * 6f);
                    float t = Time.time * 9f + _phase;
                    if (_air)
                    {
                        pos.y += Mathf.Sin(Time.time * 3f + _phase) * 0.16f;
                        rot = Quaternion.Euler(8f * _walk, 0f, Mathf.Sin(Time.time * 2f + _phase) * 5f);
                    }
                    else if (!_building)
                    {
                        pos.y += Mathf.Abs(Mathf.Sin(t)) * 0.14f * _walk;
                        rot = Quaternion.Euler(6f * _walk, 0f, Mathf.Sin(t) * 7f * _walk);
                        scale.y *= 1f + Mathf.Sin(Time.time * 2.6f + _phase) * 0.025f * (1f - _walk);
                    }

                    if (_strike < 1f)
                    {
                        _strike += dt / 0.22f;
                        float k = Mathf.Sin(Mathf.Clamp01(_strike) * Mathf.PI);
                        if (_building) scale = Vector3.Scale(scale, new Vector3(1f + 0.1f * k, 1f - 0.1f * k, 1f + 0.1f * k));
                        else
                        {
                            pos.z += 0.3f * k;
                            rot *= Quaternion.Euler(16f * k, 0f, 0f);
                        }
                    }
                }
            }

            _body.localPosition = pos;
            _body.localRotation = rot;
            _body.localScale = scale;
        }
    }
}
