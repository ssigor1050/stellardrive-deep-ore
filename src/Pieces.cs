using System;
using Ships.Interface.Model.Parts;
using Ships.Interface.Settings;
using Ships.Interface.Model.State;
using Ships.Parts.Common.Model;
using Ships.Parts.Common.Utils;
using SDModKit.Content;
using UnityEngine;

namespace DeepOre
{
    /// <summary>
    /// A moving or glowing piece of a model. It knows which part it belongs to, and works while that part is busy,
    /// which it reads from the part's own storage, so every player sees the same thing without asking the server.
    /// </summary>
    public abstract class Piece : MonoBehaviour, IContextAwarePart
    {
        private ushort _partId;
        private IShipStateRead _read;
        private object _last;
        private float _changed = -100f;

        public void SetContext(ShipPartContext context)
        {
            _partId = context.Part.PartId;
            _read = context.ShipStateRead;
        }

        protected virtual float Linger => 6f;

        protected bool Working()
        {
            if (_read == null) return false;
            StatefulPart part;
            if (!_read.TryGetStatefulPart(_partId, out part) || part == null) return false;
            object state = part.State;
            if (state != null && !ReferenceEquals(state, _last)) _changed = Time.time;
            _last = state;
            return Time.time - _changed < Linger;
        }
    }

    /// <summary>Turns a roller, a stirrer or a drill bit while its machine works.</summary>
    public sealed class Spinner : Piece
    {
        private static readonly (string Name, Vector3 Axis, float Speed)[] Kinds =
        {
            ("do_spin_y_bit", Vector3.up, 320f),
            ("do_spin_x", Vector3.right, 90f),
            ("do_spin_y", Vector3.up, 55f),
            ("do_spin_z", Vector3.forward, 120f)
        };

        private Vector3 _axis = Vector3.up;
        private float _top = 60f;
        private float _speed;

        private void Awake()
        {
            foreach (var kind in Kinds)
            {
                if (!name.StartsWith(kind.Name, StringComparison.Ordinal)) continue;
                _axis = kind.Axis;
                _top = kind.Speed;
                break;
            }
        }

        private void Update()
        {
            float want = Working() ? _top : 0f;
            _speed = Mathf.MoveTowards(_speed, want, 3f * _top * Time.deltaTime);
            if (_speed > 0f) transform.Rotate(_axis, _speed * Time.deltaTime, Space.Self);
        }
    }

    /// <summary>Firelight in the furnace, which flares while it smelts.</summary>
    public sealed class Fire : Piece
    {
        private Light _light;
        private float _heat;

        protected override float Linger => 4f;

        private void Awake()
        {
            var fire = new GameObject("DeepOreFire") { layer = gameObject.layer };
            fire.transform.SetParent(transform, false);
            MeshFilter filter = GetComponent<MeshFilter>();
            fire.transform.localPosition = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds.center
                : Vector3.zero;
            _light = fire.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(1f, 0.55f, 0.2f);
            _light.range = 3.5f;
            _light.enabled = false;
        }

        private void Update()
        {
            if (_light == null) return;
            _heat = Mathf.MoveTowards(_heat, Working() ? 1f : 0f, Time.deltaTime);
            _light.enabled = _heat > 0f;
            _light.intensity = _heat * (2f + 0.6f * Mathf.PerlinNoise(Time.time * 5f, 0f));
        }
    }

    /// <summary>The prospector's lamp, which pulses so the part is easy to find on a dark hull.</summary>
    public sealed class Beacon : Piece
    {
        private Light _light;

        private void Awake()
        {
            var lamp = new GameObject("DeepOreLamp") { layer = gameObject.layer };
            lamp.transform.SetParent(transform, false);
            _light = lamp.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = new Color(0.4f, 0.9f, 1f);
            _light.range = 4f;
        }

        private void Update()
        {
            if (_light == null) return;
            _light.intensity = 0.8f + 0.7f * Mathf.Abs(Mathf.Sin(Time.time * 1.5f));
        }
    }

    /// <summary>Gives this mod's own models their moving parts, by the start of each mesh's name.</summary>
    internal static class Models
    {
        private static readonly (string Prefix, Type Type)[] Pieces =
        {
            ("do_spin_x", typeof(Spinner)), ("do_spin_y", typeof(Spinner)), ("do_spin_z", typeof(Spinner)),
            ("do_fire", typeof(Fire)), ("do_lamp", typeof(Beacon))
        };

        public static void Dress()
        {
            foreach (string asset in ModelList.Assets)
            {
                PartSettings settings = ContentRegistry.PartByAsset(asset);
                if (settings == null || settings.part == null) continue;
                foreach (MeshFilter filter in settings.part.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.GetComponent<Piece>() != null) continue;
                    foreach (var piece in Pieces)
                    {
                        if (!filter.name.StartsWith(piece.Prefix, StringComparison.Ordinal)) continue;
                        filter.gameObject.AddComponent(piece.Type);
                        break;
                    }
                }
            }
        }
    }
}
