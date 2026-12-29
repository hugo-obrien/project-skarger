using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Scripts.Combat;
using _Project.Scripts.Units.Components;

namespace ProjectSkarger.Tests.EditMode
{
    public class UnitAnimatorControllerTests
    {
        private const string ControllerPath = "Assets/_Project/Animations/UnitAnimationController.controller";

        [Test]
        public void PlayAttack_AlternatesPunchSideForMeleeOnly()
        {
            var go = new GameObject("UnitAnimatorControllerTest");
            try
            {
                var animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
                var controller = go.AddComponent<UnitAnimatorController>();
                controller.Initialize();

                controller.SetCombatState(true, AttackType.Melee);
                controller.PlayAttack();
                Assert.IsFalse(animator.GetBool("PunchLeft"));
                controller.PlayAttack();
                Assert.IsTrue(animator.GetBool("PunchLeft"));
                controller.PlayAttack();
                Assert.IsFalse(animator.GetBool("PunchLeft"));

                controller.SetCombatState(true, AttackType.Ranged);
                controller.PlayAttack();
                Assert.IsFalse(animator.GetBool("PunchLeft"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
