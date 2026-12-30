using IMS.Domain;
using UnityEngine;

namespace IMS.View
{
    public sealed partial class BoardView3D
    {
        private bool _amber, _champion, _crystal;
        private GameObject _grove;
        private Transform _leftBanner, _rightBanner;

        private void BuildBanners()
        {
            Transform field = _playfieldGroup.transform;
            _leftBanner = field.Find("Banner_L");
            _rightBanner = field.Find("Banner_R");
            _grove = new GameObject("GroveBanners");
            _grove.transform.SetParent(field, false);
            _grove.SetActive(false);
            Sprite art = Resources.Load<Sprite>("UI/look_banner_grove");
            for (int side = -1; side <= 1; side += 2)
            {
                var flag = new GameObject("Grove").AddComponent<SpriteRenderer>();
                flag.sprite = art;
                flag.flipX = side > 0;
                flag.transform.SetParent(_grove.transform, false);
                flag.transform.position = new Vector3(side * 2.83f, 0.86f, -0.85f);
                flag.transform.rotation = _camera.transform.rotation;
                flag.transform.localScale = Vector3.one * (1.85f / art.bounds.size.y);
            }
        }

        public void ApplyLooks(ProgressState progress)
        {
            bool grove = progress.IsCosmeticActive("banner_grove");
            if (_grove != null && _grove.activeSelf != grove)
            {
                _grove.SetActive(grove);
                if (_leftBanner != null) _leftBanner.gameObject.SetActive(!grove);
                if (_rightBanner != null) _rightBanner.gameObject.SetActive(!grove);
            }
            bool crystal = progress.IsCosmeticActive("fort_crystal");
            if (_crystal != crystal)
            {
                _crystal = crystal;
                ApplyFortLook();
            }
            bool amber = progress.IsCosmeticActive("frame_amber");
            bool champion = progress.IsCosmeticActive("champion_skin");
            if (_amber == amber && _champion == champion) return;
            _amber = amber;
            _champion = champion;
            foreach (UnitVisual unit in _activeUnits)
                if (unit.Side == TeamSide.Player) RefreshLook(unit);
            if (_dragGhost != null) RefreshLook(_dragGhost);
        }

        private void RefreshLook(UnitVisual unit)
        {
            if (!unit.UsesModel) return;
            float hit = Mathf.Max(0f, unit.LastAppliedFlash);
            unit.LastAppliedFlash = -1f;
            if (unit.UsesPainted)
            {
                unit.LastAppliedChilled = !unit.PaintedChilled;
                ApplyUnitShaderState(unit, hit, Mathf.Max(0f, unit.LastAppliedGrey), Mathf.Max(0f, unit.LastAppliedAlpha > 0f ? unit.LastAppliedAlpha : 1f));
                return;
            }
            ApplyUnitShaderState(unit, hit, Mathf.Max(0f, unit.LastAppliedGrey));
        }

        private readonly MaterialPropertyBlock _armour = new MaterialPropertyBlock();

        private void ApplyChampionArmour(Renderer body)
        {
            if (body == null) return;
            // Mix teal into even red armour while keeping the sculpted details and hit state.
            body.GetPropertyBlock(_armour);
            _armour.SetColor("_TopColor", new Color(0.06f, 0.38f, 0.35f, 0.68f));
            _armour.SetFloat("_TopFrom", -1f);
            _armour.SetColor("_RimColor", new Color(1f, 0.55f, 0.12f));
            _armour.SetFloat("_RimStrength", 0.48f);
            body.SetPropertyBlock(_armour);
        }

        private void ApplyFortLook()
        {
            // Only masonry. Gems, seals, doors and captured flags have separate state.
            if (_painted || _fortVisual == null || !_fortVisual.UsesModel) return;
            Transform body = ModelUnitFactory.FindChildRecursive(_fortVisual.ModelRoot, "fort_body");
            if (body != null && body.TryGetComponent(out Renderer stone))
                ToyMaterialLibrary.ApplyBlock(stone, _crystal ? new Color(0.48f, 1.18f, 1.65f) : Color.white,
                    _crystal ? 0.15f : 0f, 0f);
        }
    }
}
