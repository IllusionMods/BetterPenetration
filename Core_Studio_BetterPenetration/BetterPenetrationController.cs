using KKAPI;
using KKAPI.Chara;
using KKAPI.Studio;
using Studio;
using UnityEngine;
using ExtensibleSaveFormat;
using System.Linq;
using BepInEx;
using System.Reflection;
using HarmonyLib;
using System.Collections;
using System.Collections.Generic;
using System;

#if AI || HS2
using AIChara;
#endif

namespace Core_BetterPenetration
{
    public class BetterPenetrationController : CharaCustomFunctionController
    {
        internal static List<BetterPenetrationController> controllers = new List<BetterPenetrationController> ();

        internal DanAgent danAgent;
        internal DanOptions danOptions;
        internal CollisionAgent collisionAgent;
        internal CollisionOptions collisionOptions;
        internal ControllerOptions controllerOptions;
        public string danEntryParentName;
        public string danEndParentName;
        public Transform danEntryChild;
        public Transform danEndChild;
        public bool danTargetsValid = false;
        internal bool isOral = false;
        internal bool isAna = false;
        internal bool isKokan = false;
        internal bool cardReloaded = false;
        internal object[] danEntryConstraint;
        internal object[] danEndConstraint;

        public const float DefaultLengthSquish = 0.6f;
        public const float DefaultGirthSquish = 0.2f;
        public const float DefaultSquishThreshold = 0.2f;
        public const float DefaultColliderLengthScale = 1f;
        public const float DefaultColliderRadiusScale = 1f;
        public const float DefaultLengthMultiplier = 1f;

#if HS2 || AI
        public const float DefaultMaxKokanPush = 0.075f;
        public const float DefaultMaxKokanPull = 0.15f;
        public const float DefaultMaxAnaPush = 0.0f;
        public const float DefaultMaxAnaPull = 0.2f;
        public const float DefaultMaxOralPush = 0.02f;
        public const float DefaultMaxOralPull = 0.1f;
        public const float DefaultPullRate = 36.0f;
        public const float DefaultOralPullRate = 18.0f;
        public const float DefaultReturnRate = 0.3f;
#else
        public const float DefaultMaxKokanPush = 0.0075f;
        public const float DefaultMaxKokanPull = 0.015f;
        public const float DefaultMaxAnaPush = 0.00f;
        public const float DefaultMaxAnaPull = 0.02f;
        public const float DefaultMaxOralPush = 0.002f;
        public const float DefaultMaxOralPull = 0.01f;
        public const float DefaultPullRate = 3.60f;
        public const float DefaultOralPullRate = 1.80f;
        public const float DefaultReturnRate = 0.03f;
#endif

        internal const ControllerOptions.AutoTarget DefaultDanAutoTarget = ControllerOptions.AutoTarget.Off;

        /// <summary>
        /// Switch this controller on or off. The card keeps its own copy of the flag and OnReload copies
        /// it back over the component, so setting the component alone is undone by the next reload.
        /// </summary>
        public void SetEnabled(bool value)
        {
            enabled = value;

            PluginData data = GetExtendedData() ?? new PluginData { version = 1 };
            data.data["Enabled"] = value;
            SetExtendedData(data);
        }

        protected override void OnCardBeingSaved(GameMode currentGameMode)
        {
            PluginData data = new PluginData { version = 1 };
            data.data.Add("Enabled", enabled);
            data.data.Add("LengthSquish", danOptions.danLengthSquish);
            data.data.Add("GirthSquish", danOptions.danGirthSquish);
            data.data.Add("SquishThreshold", danOptions.squishThreshold);
            data.data.Add("ColliderRadiusScale", danOptions.danRadiusScale);
            data.data.Add("ColliderLengthScale", danOptions.danLengthScale);
            data.data.Add("PenisLength", danOptions.danLengthMultiplier);
            data.data.Add("DanAutoTarget", controllerOptions.danAutoTarget);
            data.data.Add("MaxPush", collisionOptions.maxOralPush);
            data.data.Add("MaxPull", collisionOptions.maxOralPull);
            data.data.Add("PullRate", collisionOptions.oralPullRate);
            data.data.Add("ReturnRate", collisionOptions.oralReturnRate);
            data.data.Add("EnableBellyBulge", collisionOptions.enableBellyBulge);
            data.data.Add("BellyBulgeScale", collisionOptions.bellyBulgeScale);

            SetExtendedData(data);
        }
        protected override void OnReload(GameMode currentGameMode, bool maintainState)
        {
            danTargetsValid = false;

            PluginData data = GetExtendedData();

            float lengthSquish = DefaultLengthSquish;
            float girthSquish = DefaultGirthSquish;
            float squishThreshold = DefaultSquishThreshold;
            float colliderRadiusScale = DefaultColliderRadiusScale;
            float colliderLengthScale = DefaultColliderLengthScale;
            ControllerOptions.AutoTarget autoTarget = DefaultDanAutoTarget;
            float maxPush = DefaultMaxOralPush;
            float maxPull = DefaultMaxOralPull; 
            float pullRate = DefaultOralPullRate;
            float returnRate = DefaultReturnRate;
            bool enableBellyBulge = false;
            float bellyBulgeScale = 1.0f;

            if (data != null)
            {
                if (data.data.TryGetValue("Enabled", out var Enabled))
                    enabled = (bool)Enabled;

                if (data.data.TryGetValue("LengthSquish", out var LengthSquish))
                    lengthSquish = (float)LengthSquish;

                if (data.data.TryGetValue("GirthSquish", out var GirthSquish))
                    girthSquish = (float)GirthSquish;

                if (data.data.TryGetValue("SquishThreshold", out var SquishThreshold))
                    squishThreshold = (float)SquishThreshold;

                if (data.data.TryGetValue("ColliderRadiusScale", out var ColliderRadiusScale))
                    colliderRadiusScale = (float)ColliderRadiusScale;

                if (data.data.TryGetValue("ColliderLengthScale", out var ColliderLengthScale))
                    colliderLengthScale = (float)ColliderLengthScale;

                if (data.data.TryGetValue("DanAutoTarget", out var DanAutoTarget))
                    autoTarget = (ControllerOptions.AutoTarget)DanAutoTarget;

                if (data.data.TryGetValue("MaxPush", out var MaxPush))
                    maxPush = (float)MaxPush;

                if (data.data.TryGetValue("MaxPull", out var MaxPull))
                    maxPull = (float)MaxPull;

                if (data.data.TryGetValue("PullRate", out var PullRate))
                    pullRate = (float)PullRate;

                if (data.data.TryGetValue("ReturnRate", out var ReturnRate))
                    returnRate = (float)ReturnRate;

                if (data.data.TryGetValue("EnableBellyBulge", out var EnableBellyBulge))
                    enableBellyBulge = (bool)EnableBellyBulge;

                if (data.data.TryGetValue("BellyBulgeScale", out var BellyBulgeScale))
                    bellyBulgeScale = (float)BellyBulgeScale;
            }

            danOptions = new DanOptions(colliderRadiusScale, colliderLengthScale, lengthSquish, girthSquish, squishThreshold, false, 10.0f);
            // Not a ctor argument, so it's set after the options are built
            if (data != null && data.data.TryGetValue("PenisLength", out var PenisLength))
                danOptions.danLengthMultiplier = (float)PenisLength;
            collisionOptions = new CollisionOptions(maxPush, maxPull, pullRate, returnRate, enableBellyBulge, bellyBulgeScale);
            controllerOptions = new ControllerOptions(autoTarget);
            cardReloaded = true;

            base.OnReload(currentGameMode, maintainState);
        }

        protected override void Start()
        {
            controllers.Add(this);

            base.Start();
        }

        protected override void OnDestroy()
        {
            controllers.Remove(this);

            ClearDanAgent();
            base.OnDestroy();
        }

        protected override void Update()
        {
            if (cardReloaded)
            {
                InitializeDanAgent();
                cardReloaded = false;
            }

            base.Update();
        }

        // True if NodesConstraints holds a constraint on this penis's entry target that is switched off,
        // or one that auto-targeting did not create.
        private bool SceneConstrainsDanEntry(BaseUnityPlugin plugin)
        {
            if (danEntryChild == null)
                return false;

            IList constraintsList = Traverse.Create(plugin).Field<IList>("_constraints").Value;
            if (constraintsList == null)
                return false;

            foreach (var constraint in constraintsList)
            {
                if (constraint == null)
                    continue;

                Traverse constraintTraverse = Traverse.Create(constraint);
                if (constraintTraverse.Field<Transform>("childTransform").Value != danEntryChild)
                    continue;

                // Switched off: someone took this penis out on purpose (by hand or from Timeline), even
                // if auto-target made the constraint in the first place.
                if (!constraintTraverse.Field<bool>("enabled").Value)
                    return true;

                string alias = constraintTraverse.Field<string>("alias").Value;
                if (alias == null || !alias.EndsWith("Penis First Target"))
                    return true;
            }
            return false;
        }

        internal void CheckAutoTarget(BaseUnityPlugin plugin)
        {
            if (controllerOptions.danAutoTarget == ControllerOptions.AutoTarget.Off || !danTargetsValid)
                return;

            // A penis the scene constrains itself is driven by hand: switching that constraint off means
            // "out", not "find a new target". Auto-targeting it anyway added a second pair of constraints
            // pulling it back in. Only constraints auto-target made itself are its own to replace.
            if (SceneConstrainsDanEntry(plugin))
                return;

            string targetTransform = BoneNames.BPKokanTarget;
            if (controllerOptions.danAutoTarget == ControllerOptions.AutoTarget.Oral)
                targetTransform = BoneNames.HeadTarget;
            else if (controllerOptions.danAutoTarget == ControllerOptions.AutoTarget.Anal)
                targetTransform = BoneNames.AnaTarget;

            var potentialTargets = FindObjectsOfType<Transform>().Where(x => x.name.Equals(targetTransform));
            if (potentialTargets == null)
                return;

            Transform autoTarget = null;
            float currentTargetDistance = danAgent.m_baseDanLength * 2.0f;

            foreach (var potentialTarget in potentialTargets)
            {
                if (potentialTarget.GetComponentInParent<ChaControl>() == danAgent.m_danCharacter)
                    continue;

                var potentialTargetDistance = Vector3.Distance(danAgent.m_danPoints.GetDanEndPosition(), potentialTarget.position);

                if (potentialTargetDistance >= currentTargetDistance)
                    continue;

                autoTarget = potentialTarget;
                currentTargetDistance = potentialTargetDistance;
            }

            if (autoTarget == null)
                return;

            var collisionAgent = autoTarget.GetComponentInParent<ChaControl>();

            if (danEntryConstraint != null && danEntryConstraint.GetValue(1) != null && 
                danEntryConstraint.GetValue(1).ToString() == autoTarget.name &&
                collisionAgent == this.collisionAgent?.m_collisionCharacter)
            {
                return;
            }

            RemoveDanConstraints(plugin);
            RemoveCollisionAgent(isKokan, isAna);

            Transform danEntryParent = autoTarget;
            danEntryParentName = autoTarget.name;
            isKokan = danEntryParentName.Contains("Vagina");
            isAna = danEntryParentName.Contains("Ana");
            isOral = danEntryParentName.Contains("Mouth");

            SetCollisionAgent(collisionAgent, isKokan, isAna, isOral);

#if AI || HS2
            Vector3 headOffset = new Vector3(0f, -0.05f, 0.02f);
#else
            Vector3 headOffset = new Vector3(0f, -0.01f, 0f);
#endif

            danEntryConstraint = new object[] { 
                true, 
                danEntryParent, 
                danEntryChild, 
                true, 
                (danEntryParentName == BoneNames.HeadTarget)? headOffset: Vector3.zero, 
                false,
                Quaternion.identity,
                false, 
                Vector3.zero, 
                $"{danAgent.m_danCharacter.fileParam.fullname} Penis First Target" };

            Transform danEndParent;
            if (danEntryParentName == BoneNames.HeadTarget)
                danEndParent = Tools.GetTransformOfChaControl(collisionAgent, BoneNames.InnerHeadTarget);
            else
                danEndParent = Tools.GetTransformOfChaControl(collisionAgent, BoneNames.InnerTarget);

            danEndParentName = danEndParent.name;

            danEndConstraint = new object[] { 
                true,
                danEndParent, 
                danEndChild, 
                true, 
                Vector3.zero, 
                false,
                Quaternion.identity, 
                false, 
                Vector3.zero, 
                $"{danAgent.m_danCharacter.fileParam.fullname} Penis Second Target" };

            AddDanConstraints(plugin, danEntryParent, danEndParent);
        }

        protected void LateUpdate()
        {
            if (!danTargetsValid || danEntryChild == null || danEndChild == null)
                return;

            danAgent.SetDanTarget(danEntryChild.position, danEndChild.position, collisionAgent, isKokan, isOral, isAna);
        }

        public void ClearDanAgent()
        {
            danTargetsValid = false;
            danEntryChild = null;
            danEndChild = null;

            if (danAgent == null)
                return;

            danAgent.ClearDanAgent();
            danAgent = null;
        }

        public void InitializeDanAgent()
        {
            ClearDanAgent();

            danEntryChild = Tools.GetTransformOfChaControl(ChaControl, BoneNames.BPDanEntryTarget);
            danEndChild = Tools.GetTransformOfChaControl(ChaControl, BoneNames.BPDanEndTarget);

            if (danEntryChild == null || danEndChild == null)
                return;

            if (controllerOptions == null)
                controllerOptions = new ControllerOptions(DefaultDanAutoTarget);

            if (danOptions == null)
                danOptions = new DanOptions(DefaultColliderRadiusScale, DefaultColliderLengthScale, DefaultLengthSquish, DefaultGirthSquish, DefaultSquishThreshold, false, 2.0f);

            if (collisionOptions == null)
                collisionOptions = new CollisionOptions(DefaultMaxOralPush, DefaultMaxOralPull, DefaultOralPullRate, DefaultReturnRate, false, 1.0f);

            danAgent = new DanAgent(ChaControl, danOptions);
            danTargetsValid = true;

            InitializeTama();
        }

        // Some of the dan bones have Studio FK nodes in the shared Body group, so a scene saved with body FK on
        // comes back with FKCtrl holding them over the dan agent's pose. Releases only the dan bones from FK.
        public void ReleaseDanBonesFromFK(OCIChar ociChar = null)
        {
            // Only once a target has been picked up, so an unused penis can still be posed by hand.
            if (!danTargetsValid || !enabled || danAgent == null || !danAgent.m_danPointsFound ||
                collisionAgent == null || collisionAgent.m_collisionCharacter == null)
                return;

            if (ociChar == null)
                ociChar = ChaControl.GetOCIChar();

            if (ociChar == null || ociChar.fkCtrl == null)
                return;

            bool keepFK = TimelineRotatesDanBone(ociChar);
            foreach (var targetInfo in ociChar.fkCtrl.listBones)
            {
                if (targetInfo == null || targetInfo.gameObject == null || !IsDanBone(targetInfo.gameObject.name))
                    continue;

                if (keepFK && danBonesReleased.Remove(targetInfo))
                    targetInfo.enable = true;
                else if (!keepFK && targetInfo.enable)
                {
                    targetInfo.enable = false;
                    danBonesReleased.Add(targetInfo);
                }
            }
        }

        private readonly HashSet<FKCtrl.TargetInfo> danBonesReleased = new HashSet<FKCtrl.TargetInfo>();

        // Compatibility hack: older scenes bend the penis by rotating a dan bone's FK node in Timeline, so those
        // characters keep the bones in FK. Timeline loads after the first release, hence the bones given back.
        private static bool TimelineRotatesDanBone(OCIChar ociChar)
        {
            var interpolables = Traverse.CreateWithType("Timeline.Timeline").Field("_self").Field("_interpolables").GetValue() as IDictionary;
            if (interpolables == null)
                return false;

            foreach (object interpolable in interpolables.Values)
            {
                var traverse = Traverse.Create(interpolable);
                if (traverse.Field("oci").GetValue() == ociChar && traverse.Field("id").GetValue() as string == "guideObjectRot" &&
                    traverse.Field("parameter").GetValue() is GuideObject guideObject && guideObject.transformTarget != null &&
                    IsDanBone(guideObject.transformTarget.name))
                    return true;
            }
            return false;
        }

        private static bool IsDanBone(string boneName)
        {
            return BoneNames.DanBones.Contains(boneName) || BoneNames.VirtualDanBones.Contains(boneName) ||
                   boneName == BoneNames.BPDanEnd || boneName == BoneNames.TamaTop;
        }

        public void ClearTama()
        {
            if (danAgent == null)
                return;

            danAgent.ClearTama();
       }

        public void InitializeTama()
        {
            if (danAgent == null)
                return;

            danAgent.InitializeTama();

            if (collisionAgent == null || collisionAgent.m_collisionCharacter == null)
                return;

            danAgent.AddTamaColliders(collisionAgent.m_collisionCharacter);
        }

        // Off and on again: off puts the bones back to the bind pose through InitTransforms, on
        // re-seats the particles there and wakes a bone that had gone quiet.
        private static void CycleParticles(CollisionAgent agent)
        {
            agent.EnableParticles(false);
            agent.EnableParticles(true);
        }

        // NodesConstraints only reports a constraint when it is added, so toggling one later, by
        // hand or from Timeline, never reaches BP. Work the target out from what is enabled now.
        internal void CheckConstraintTarget(BaseUnityPlugin plugin)
        {
            if (!danTargetsValid || danEntryChild == null)
                return;

            IList constraintsList = Traverse.Create(plugin).Field<IList>("_constraints").Value;
            if (constraintsList == null)
                return;

            // Last enabled one wins, same as AfterAddConstraint leaves behind when a scene has two.
            Transform danEntryParent = null;
            foreach (var constraint in constraintsList)
            {
                if (constraint == null)
                    continue;

                Traverse constraintTraverse = Traverse.Create(constraint);
                if (!constraintTraverse.Field<bool>("enabled").Value ||
                    constraintTraverse.Field<Transform>("childTransform").Value != danEntryChild)
                    continue;

                Transform parentTransform = constraintTraverse.Field<Transform>("parentTransform").Value;
                if (parentTransform != null)
                    danEntryParent = parentTransform;
            }

            if (danEntryParent == null)
            {
                RemoveCollisionAgent(isKokan, isAna);
                return;
            }

            var targetChaControl = danEntryParent.GetComponentInParent<ChaControl>();
            if (targetChaControl == null ||
                (collisionAgent != null && collisionAgent.m_collisionCharacter == targetChaControl))
                return;

            SetCollisionAgent(targetChaControl, danEntryParent.name == BoneNames.BPKokanTarget,
                              danEntryParent.name == BoneNames.AnaTarget,
                              danEntryParent.name == BoneNames.HeadTarget);
        }

        public void SetCollisionAgent(ChaControl target, bool kokanTarget, bool anaTarget, bool oralTarget)
        {
            if (danAgent == null || controllerOptions == null || !danTargetsValid)
                return;

            if (collisionAgent != null && collisionAgent.m_collisionCharacter != null)
            {
                danAgent.RemoveDanCollidersFromTarget(collisionAgent.m_collisionCharacter, isKokan, isAna);
                danAgent.RemoveTamaColliders();
                // Removing the colliders leaves the bones in the shape they were pushed into.
                CycleParticles(collisionAgent);
            }

            collisionAgent = new CollisionAgent(target, collisionOptions);

            isKokan = kokanTarget;
            isAna = anaTarget;
            isOral = oralTarget;

            if (isKokan)
                danAgent.AddDanCollidersToTargetKokan(collisionAgent.m_collisionCharacter, collisionOptions.enableBellyBulge);

            if (isAna)
                danAgent.AddDanCollidersToTargetAna(collisionAgent.m_collisionCharacter);

            danAgent.AddTamaColliders(collisionAgent.m_collisionCharacter, false);

            // New colliders move nothing, so a bone that has gone quiet never tests them.
            CycleParticles(collisionAgent);

            // Now driving the shaft at a target, so it can't stay parked on an FK node.
            ReleaseDanBonesFromFK();
        }
        
        public void SetBellyColliders(bool enable)
        {
            if (!isKokan || collisionAgent == null || collisionAgent.m_collisionCharacter == null)
                return;

            if (enable)
                danAgent.AddDanCollidersToTargeBelly(collisionAgent.m_collisionCharacter);
            else
                danAgent.RemoveDanCollidersFromTargetBelly(collisionAgent.m_collisionCharacter);
        }

        public void RemoveCollisionAgent(bool wasKokan, bool wasAna)
        {
            if (danAgent == null || controllerOptions == null || !danTargetsValid || collisionAgent == null || collisionAgent.m_collisionCharacter == null)
                return;

            danAgent.RemoveDanCollidersFromTarget(collisionAgent.m_collisionCharacter, wasKokan, wasAna);
            danAgent.RemoveTamaColliders();
            CycleParticles(collisionAgent);

            collisionAgent = null;
        }

        public void SaveConstraintParams(bool isEntry, object[] constraintParams)
        {
            if (isEntry)
            {
                danEntryConstraint = constraintParams;
                danEntryParentName = constraintParams.GetValue(1) as string;

                isKokan = danEntryParentName.Contains("Vagina");
                isAna = danEntryParentName.Contains("Ana");
                isOral = danEntryParentName.Contains("Mouth");
            }
            else
            {
                danEndConstraint = constraintParams;
                danEndParentName = constraintParams.GetValue(1) as string;
            }
        }

        public void AddDanConstraints(BaseUnityPlugin plugin, Transform danEntryParent = null, Transform danEndParent = null)
        {
            if (!danTargetsValid || collisionAgent == null || collisionAgent.m_collisionCharacter == null)
                return;

            // On reload there's no explicit parent so it's looked up by name, which can match a different same-named
            // object and stack a second link on the same bone. Skip if this bone is already constrained.
            if (danEntryConstraint != null && (danEntryParent != null || !DanBoneAlreadyConstrained(plugin, danEntryChild)))
            {
                var parentTransform = danEntryParent;
                if (parentTransform == null && !danEntryParentName.IsNullOrEmpty())
                    parentTransform = Tools.GetTransformOfChaControl(collisionAgent.m_collisionCharacter, danEntryParentName);
                if (parentTransform == null && danEntryConstraint.GetValue(1) != null)
                    parentTransform = Tools.GetTransformOfChaControl(collisionAgent.m_collisionCharacter, danEntryConstraint.GetValue(1) as string);

                if (parentTransform != null)
                {
                    danEntryConstraint.SetValue(parentTransform, 1);
                    danEntryConstraint.SetValue(danEntryChild, 2);
                    Traverse.Create(plugin)
                            .Method("AddConstraint", new Type[] { typeof(bool), typeof(Transform), typeof(Transform), typeof(bool), typeof(Vector3), typeof(bool), typeof(Quaternion), typeof(bool), typeof(Vector3), typeof(string) })
                            .GetValue(danEntryConstraint);
                }
            }

            if (danEndConstraint != null && (danEndParent != null || !DanBoneAlreadyConstrained(plugin, danEndChild)))
            {
                var parentTransform = danEndParent;
                if (parentTransform == null && !danEndParentName.IsNullOrEmpty())
                    parentTransform = Tools.GetTransformOfChaControl(collisionAgent.m_collisionCharacter, danEndParentName);
                if (parentTransform == null && danEndConstraint.GetValue(1) != null)
                    parentTransform = Tools.GetTransformOfChaControl(collisionAgent.m_collisionCharacter, danEndConstraint.GetValue(1) as string);

                if (parentTransform != null)
                {
                    danEndConstraint.SetValue(parentTransform, 1);
                    danEndConstraint.SetValue(danEndChild, 2);
                    Traverse.Create(plugin)
                            .Method("AddConstraint", new Type[] { typeof(bool), typeof(Transform), typeof(Transform), typeof(bool), typeof(Vector3), typeof(bool), typeof(Quaternion), typeof(bool), typeof(Vector3), typeof(string) })
                            .GetValue(danEndConstraint);
                }
            }
        }

        // True if NodesConstraints already has a constraint whose child is this dan bone.
        private bool DanBoneAlreadyConstrained(BaseUnityPlugin plugin, Transform danBone)
        {
            if (danBone == null)
                return false;

            IList constraintsList = Traverse.Create(plugin).Field<IList>("_constraints").Value;
            if (constraintsList == null)
                return false;

            foreach (var constraint in constraintsList)
            {
                if (constraint == null)
                    continue;

                Transform childTransform = Traverse.Create(constraint).Field<Transform>("childTransform").Value;
                if (childTransform == danBone)
                    return true;
            }

            return false;
        }

        public void RemoveDanConstraints(BaseUnityPlugin plugin)
        {
            if (danEntryChild == null || danEndChild == null || collisionAgent == null)
                return;

            danEntryParentName = null;
            danEndParentName = null;
            isKokan = false;
            isAna = false;
            isOral = false;

            var pluginTraverse = Traverse.Create(plugin);
            if (pluginTraverse == null)
                return;

            IList constraintsList = pluginTraverse.Field<IList>("_constraints").Value;
            if (constraintsList == null)
                return;

            for (int constraintIndex = constraintsList.Count -1; constraintIndex >= 0; constraintIndex--)
            {
                var constraint = constraintsList[constraintIndex];
                if (constraint == null)
                    continue;

                Traverse constraintTraverse = Traverse.Create(constraint);
                if (constraintTraverse == null)
                    continue;

                Transform childTransform = constraintTraverse.Field<Transform>("childTransform").Value;
                if (childTransform == null || childTransform.GetComponentInParent<ChaControl>() != danAgent.m_danCharacter || (childTransform.name != BoneNames.BPDanEntryTarget && childTransform.name != BoneNames.BPDanEndTarget))
                    continue;

                plugin.GetType().GetMethod("RemoveConstraintAt", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, new object[] { constraintIndex });
            }
        }

        public bool Enabled
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return false;

                return enabled;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                enabled = value;
            }
        }

        public float DanLengthSquish
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultLengthSquish;

                return danOptions.danLengthSquish;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.danLengthSquish = value;
                danAgent.UpdateDanOptions(danOptions);
            }
        }

        public float DanGirthSquish
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultGirthSquish;

                return danOptions.danGirthSquish;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.danGirthSquish = value;
                danAgent.UpdateDanOptions(danOptions);
            }
        }

        public float DanSquishThreshold
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultSquishThreshold;

                return danOptions.squishThreshold;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.squishThreshold = value;
                danAgent.UpdateDanOptions(danOptions);
            }
        }

        public float DanColliderRadiusScale
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultColliderRadiusScale;

                return danOptions.danRadiusScale;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.danRadiusScale = value;
                danAgent.UpdateDanColliders(danOptions.danRadiusScale, danOptions.danLengthScale);
            }
        }

        public float DanColliderLengthScale
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultColliderLengthScale;

                return danOptions.danLengthScale;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.danLengthScale = value;
                danAgent.UpdateDanColliders(danOptions.danRadiusScale, danOptions.danLengthScale);
            }
        }

        // Same as DanColliderLengthScale above, but for the length
        public float DanLengthMultiplier
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultLengthMultiplier;

                return danOptions.danLengthMultiplier;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                danOptions.danLengthMultiplier = value;
                danAgent.UpdateDanColliders(danOptions.danRadiusScale, danOptions.danLengthScale);
            }
        }

        public int DanAutoTarget
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return (int)DefaultDanAutoTarget;

                return (int)controllerOptions.danAutoTarget;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                controllerOptions.danAutoTarget = (ControllerOptions.AutoTarget)value;
            }
        }

        public float MaxPull
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultMaxOralPull;

                return collisionOptions.maxOralPull;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                collisionOptions.maxOralPull = value;
            }
        }

        public float MaxPush
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultMaxOralPush;

                return collisionOptions.maxOralPush;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                collisionOptions.maxKokanPush = value;
                collisionOptions.maxAnaPush = value;
                collisionOptions.maxOralPush = value;
            }
        }

        public float PullRate
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultPullRate;

                return collisionOptions.oralPullRate;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                collisionOptions.kokanPullRate = value;
				collisionOptions.anaPullRate = value;
                collisionOptions.oralPullRate = value;
            }
        }

        public float ReturnRate
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return DefaultReturnRate;

                return collisionOptions.oralReturnRate;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                collisionOptions.kokanReturnRate = value;
				collisionOptions.anaReturnRate = value;
                collisionOptions.oralReturnRate = value;
            }
        }

        public bool EnableBellyBulge
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return false;

                return collisionOptions.enableBellyBulge;
            }
            set
            {
                if (danAgent == null || !danTargetsValid)
                    return;

                collisionOptions.enableBellyBulge = value;
                SetBellyColliders(collisionOptions.enableBellyBulge);
            }
        }

        public float BellyBulgeScale
        {
            get
            {
                if (danAgent == null || controllerOptions == null || !danTargetsValid)
                    return 1.0f;

                return collisionOptions.bellyBulgeScale;
            }
            set
            {
                if (danAgent == null || !danTargetsValid || collisionAgent == null)
                    return;

                collisionOptions.bellyBulgeScale = value;
                collisionAgent.UpdateBellyBones(collisionOptions.bellyBulgeScale);
            }
        }

    }
}
