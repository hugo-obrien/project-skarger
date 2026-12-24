using System;
using UnityEngine;

namespace _Project.Scripts.Units.Stats {
    
    [Serializable]
    public class UnitStats {

        public const float MinSpeed = 0.05f;
        public const float MinMaxHealth = 1f;

        [Header("Movement")] 
        [Min(MinSpeed)] public float walkSpeed = 2.5f;
        [Min(MinSpeed)] public float runSpeed = 3.5f;
        [Min(0f)] public float runDistanceThreshold = 4.0f;
        [Min(0f)] public float acceleration = 16f;
        [Min(0f)] public float stoppingDistance = 0.1f;
        
        [Header("Turn")]
        [Min(0f)] public float turnSpeed = 14f;

        [Header("Pathfinding")]
        [Min(0.05f)]
        public float destinationSnapDistance = 1.0f;

        [Header("Interaction")]
        [Min(0.1f)] public float interactionDistance = 2.0f;

        [Header("Health")] 
        [Min(MinMaxHealth)] public float maxHealth = 100f;

        [Header("Death")] [Min(0f)] 
        public float deathAnimationDuration = 1.5f;

        [Header("Combat")] 
        public CombatStats combat = new CombatStats();

    }
}