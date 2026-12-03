using UnityEngine;
using NodeWar.View;

namespace NodeWar.Input
{
    public class HitFlashRouter : MonoBehaviour
    {
        private PointerGestureSource source;
        private Transform[] villagerTransforms;

        public void Initialize(PointerGestureSource gestureSource)
        {
            Unsubscribe();
            source = gestureSource ?? throw new System.ArgumentNullException(nameof(gestureSource));
            Subscribe();
        }
        public void SetVillagerTransforms(Transform[] transforms)
        {
            villagerTransforms = transforms ?? throw new System.ArgumentNullException(nameof(transforms));
        }

        private void Subscribe()
        {
            if (source == null) return;
            source.OnPointerDown += HandleFlashTarget;
            source.OnTap += HandleFlashTarget;
        }

        private void Unsubscribe()
        {
            if (source == null) return;
            source.OnPointerDown -= HandleFlashTarget;
            source.OnTap -= HandleFlashTarget;
        }

        private void OnDestroy() => Unsubscribe();

        private void HandleFlashTarget(GestureTarget target)
        {
            if (target.kind != GestureTargetKind.Villager) return;
            if (target.id < 0 || target.id >= villagerTransforms.Length) return;

            Transform t = villagerTransforms[target.id];
            if (t == null) throw new System.InvalidOperationException("A picked villager must have a transform.");

            // Looked up per press rather than cached: this runs once per touch,
            // not per frame, and it cannot go stale when villagers respawn.
            VillagerFlash flash = t.GetComponent<VillagerFlash>();
            if (flash == null) throw new System.InvalidOperationException("A picked villager must have flash feedback.");
            flash.Flash();
        }
    }
}
