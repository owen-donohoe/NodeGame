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
            if (transforms == null) throw new System.ArgumentNullException(nameof(transforms));
            for (int i = 0; i < transforms.Length; i++)
                if (transforms[i] == null || transforms[i].GetComponent<VillagerFlash>() == null)
                    throw new System.ArgumentException("Every villager requires a transform with flash feedback.", nameof(transforms));
            villagerTransforms = transforms;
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

            // Looked up per press rather than cached: this runs once per touch,
            // not per frame, and it cannot go stale when villagers respawn.
            VillagerFlash flash = t.GetComponent<VillagerFlash>();
            flash.Flash();
        }
    }
}
