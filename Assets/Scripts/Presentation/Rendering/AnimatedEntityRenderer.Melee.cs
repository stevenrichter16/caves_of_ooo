using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class AnimatedEntityRenderer
    {
        private EntityView _meleeActor;
        private Cell _meleeTargetCell;
        private ToolFieldGuide.MeleeWeaponVisual _meleeVisual;
        private float _meleeTime;
        private int _meleeX, _meleeY, _meleeFacing;
        private bool _meleePreviousFlip;

        public bool IsMeleeSwingActive => _meleeActor != null;
        public string ActiveMeleeWeaponKey => _meleeActor != null ? _meleeVisual.Key : null;

        private void EnsureWorkPlanes(EntityView owner)
        {
            if (_work != null) return;
            _workBack = CreateWorkPlane("Tool worksite", owner);
            _workFront = CreateWorkPlane("Tool action", owner);
            _work = new ToolFieldGuide.WorkArt
            {
                back = new ToolFieldGuide.Sheet(_workBack),
                front = new ToolFieldGuide.Sheet(_workFront)
            };
        }

        private SpriteRenderer CreateWorkPlane(string label, EntityView owner)
        {
            var plane = new GameObject(label, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            plane.transform.SetParent(transform, false);
            plane.gameObject.layer = owner.Body.gameObject.layer;
            plane.sharedMaterial = owner.Body.sharedMaterial;
            return plane;
        }

        private static Entity ResolvePrimaryMeleeWeapon(Entity attacker)
        {
            if (attacker == null) return null;
            var body = attacker.GetPart<Body>();
            if (body != null)
            {
                var attacks = CombatSystem.PreviewHandAttacks(attacker);
                Entity firstNatural = null;
                for (int i = 0; i < attacks.Count; i++)
                {
                    var weaponEntity = attacks[i].Weapon?.ParentEntity;
                    if (weaponEntity == null) continue;
                    // Prefer an equipped hand item over a default natural fist behavior
                    bool isEquippedItem = attacks[i].BodyPart?.Equipped == weaponEntity;
                    if (isEquippedItem) return weaponEntity;
                    if (firstNatural == null
                        && !string.Equals(weaponEntity.BlueprintName, "Fist", System.StringComparison.OrdinalIgnoreCase)
                        && (weaponEntity.BlueprintName == null || !weaponEntity.BlueprintName.StartsWith("NaturalWeapon_", System.StringComparison.OrdinalIgnoreCase)))
                        firstNatural = weaponEntity;
                }
                if (firstNatural != null) return firstNatural;
            }
            var inv = attacker.GetPart<InventoryPart>();
            return inv?.GetEquippedWithPart<MeleeWeaponPart>();
        }

        private bool TryStartMeleeSwing(Entity attacker, Entity defender, Zone zone, EntityView view)
        {
            if (!_flatPixelMode || !_presentationVisible || !isActiveAndEnabled
                || zone != _zone || attacker == null || !attacker.HasTag("Player")
                || defender == null || ReferenceEquals(attacker, defender)) return false;
            if (!defender.HasTag("Creature") && defender.GetStat("Hitpoints") == null) return false;

            Cell targetCell = zone.GetEntityCell(defender);
            if (targetCell == null || targetCell.ParentZone != zone || !targetCell.IsVisible || !targetCell.Explored) return false;
            Cell originCell = zone.GetEntityCell(attacker);
            if (originCell == null || originCell.ParentZone != zone) return false;
            if (Mathf.Abs(originCell.X - targetCell.X) > 2 || Mathf.Abs(originCell.Y - targetCell.Y) > 2) return false;

            var visual = ToolFieldGuide.ResolveMeleeWeapon(ResolvePrimaryMeleeWeapon(attacker));
            EndWork();
            EndMeleeSwing();
            view.CellX = originCell.X;
            view.CellY = originCell.Y;
            view.HasPendingReaction = false;
            BeginState(view, EntityVisualState.Attack, visual.Duration);
            view.RootTransform.position = CellAnchor(originCell.X, originCell.Y, attacker);

            _meleeActor = view;
            _meleeTargetCell = targetCell;
            _meleePreviousFlip = view.Body.flipX;
            _meleeVisual = visual;
            EnsureWorkPlanes(view);

            Vector3 targetAnchor = CellAnchor(targetCell.X, targetCell.Y);
            if (zone.UpperLayout != null)
                targetAnchor.y += ArchwayArt.FootHeight(targetCell) / PixelsPerWorldUnit;
            Vector3 delta = (targetAnchor - view.RootTransform.position) * PixelsPerWorldUnit;

            _meleeFacing = delta.x < 0f || (Mathf.Approximately(delta.x, 0f) && _meleePreviousFlip) ? -1 : 1;
            _meleeX = 76 + Mathf.RoundToInt(delta.x * _meleeFacing);
            _meleeY = 44 + Mathf.RoundToInt(delta.y) + 10;

            Vector3 origin = view.RootTransform.position - new Vector3(76 * _meleeFacing, 44, 0) / PixelsPerWorldUnit;
            _workBack.transform.position = _workFront.transform.position = origin;
            _workBack.transform.localScale = _workFront.transform.localScale = new Vector3(_meleeFacing, 1, 1);
            _workBack.sortingOrder = view.Body.sortingOrder - 1;
            _workFront.sortingOrder = view.Body.sortingOrder + 2;
            _workBack.color = _workFront.color = Color.white;
            _workBack.enabled = _workFront.enabled = false;
            _meleeTime = 0f;
            return true;
        }

        private void AdvanceMeleeSwing(float delta, ref Vector3 scale, ref Quaternion rotation)
        {
            float duration = Mathf.Max(0.18f, _meleeVisual.Duration);
            _meleeTime += delta;
            if (_meleeTime >= duration || _meleeTargetCell == null || !_meleeTargetCell.IsVisible || !_meleeTargetCell.Explored)
            {
                EndMeleeSwing();
                return;
            }

            float u = Mathf.Clamp01(_meleeTime / duration);
            var view = _meleeActor;
            _workBack.enabled = _workFront.enabled = true;
            _work.MeleeFrame(_meleeX, _meleeY, _meleeVisual, u);

            if (view.Lids) view.Lids.enabled = false;
            view.Body.flipX = _meleeFacing < 0;
            view.Body.sprite = view.Asset.GetFrame(
                _work.strike ? EntityVisualState.Attack : EntityVisualState.Idle,
                EntityVisualFacing.East, 0);
            view.BodyTransform.localPosition += new Vector3(
                (_work.actorX - 76) * _meleeFacing,
                _work.actorY - 44, 0) / PixelsPerWorldUnit;
            scale.y *= 1f - _work.crouch * 0.16f;
            rotation *= Quaternion.Euler(0, 0, _work.lean * _meleeFacing);

            float opacity = Mathf.Min(Mathf.Clamp01(u / 0.12f), Mathf.Clamp01((1f - u) / 0.18f));
            _workBack.color = _workFront.color = new Color(1f, 1f, 1f, opacity);
        }

        private void EndMeleeSwing()
        {
            if (_meleeActor == null) return;
            _meleeActor.Body.flipX = _meleePreviousFlip;
            if (_workBack) _workBack.enabled = false;
            if (_workFront) _workFront.enabled = false;
            _meleeTargetCell = null;
            _meleeActor = null;
            _meleeTime = 0f;
        }
    }
}
