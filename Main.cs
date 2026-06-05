using MelonLoader;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;

[assembly: MelonInfo(typeof(GrannyGreatGrandpaMod.Main), "Great Grandfather Entity", "1.0.0", "Afif")]
[assembly: MelonGame(null, null)] 

namespace GrannyGreatGrandpaMod
{
    public class Main : MelonMod
    {
        private GameObject? greatGrandpaEntity;
        private bool hasAttemptedSpawn = false;
        private string currentSceneName = "";

        public override void OnInitializeMelon()
        {
            ClassInjector.RegisterTypeInIl2Cpp<GreatGrandfatherBrain>();
            MelonLogger.Msg("Great-Grandfather custom component registered successfully.");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            currentSceneName = sceneName;
            hasAttemptedSpawn = false;
            MelonLogger.Msg($"Entered Scene: {sceneName}");
        }

        public override void OnUpdate()
        {
            if (!hasAttemptedSpawn && !string.IsNullOrEmpty(currentSceneName) && !currentSceneName.ToLower().Contains("menu"))
            {
                GameObject originalGrandpa = FindRealGrandpaVisuals();

                if (originalGrandpa != null)
                {
                    hasAttemptedSpawn = true; 
                    MelonLogger.Msg($"Real visual character identified: [{originalGrandpa.name}]. Deploying modifications...");

                    greatGrandpaEntity = UnityEngine.Object.Instantiate(originalGrandpa);
                    greatGrandpaEntity.name = "GreatGrandfather";

                    // Safely clear old native AI drivers on the clone
                    foreach (var component in greatGrandpaEntity.GetComponents<Component>())
                    {
                        var typeName = component.GetIl2CppType().Name;
                        if (typeName.Contains("AI") || typeName.Contains("NavMesh") || typeName.Contains("Wander"))
                        {
                            UnityEngine.Object.Destroy(component);
                        }
                    }

                    greatGrandpaEntity.AddComponent<GreatGrandfatherBrain>();
                    MelonLogger.Msg("Great-Grandfather successfully spawned with wall-passing tactical tracking!");
                }
            }
        }

        private GameObject? FindRealGrandpaVisuals()
        {
            var renderers = UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>();
            foreach (var renderer in renderers)
            {
                GameObject obj = renderer.gameObject;
                while (obj.transform.parent != null && !obj.name.ToLower().Contains("grandpa"))
                {
                    obj = obj.transform.parent.gameObject;
                }

                if (obj.name.ToLower().Contains("grandpa") && !obj.name.Contains("HitGrandpa") && !obj.name.Contains("GreatGrandfather"))
                {
                    return obj;
                }
            }
            return null;
        }
    }

    public class GreatGrandfatherBrain : MonoBehaviour
    {
        private GameObject? playerTarget;
        private Camera? mainCamera;
        private float sniperCooldown = 0f;

        private const float VisionRange = 60f; // Expanded alert aura range
        private const float CloseRangeLimit = 5f;
        private const float SniperInterval = 3f;
        private const float MoveSpeed = 3.2f; // Constant stalking velocity

        public GreatGrandfatherBrain(System.IntPtr ptr) : base(ptr) { }

        void Start()
        {
            MelonLogger.Msg("Great-Grandfather wall-hacking hunt routine online.");
            playerTarget = GameObject.Find("Player");
            if (playerTarget == null) playerTarget = GameObject.FindGameObjectWithTag("Player");
            mainCamera = Camera.main;
        }

        void Update()
        {
            if (playerTarget == null) return;

            float distanceToPlayer = Vector3.Distance(transform.position, playerTarget.transform.position);

            // Constantly lock his rotation onto your position, turning him into a persistent stalker
            Vector3 lookDirection = playerTarget.transform.position - transform.position;
            lookDirection.y = 0; 
            if (lookDirection != Vector3.zero)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), Time.deltaTime * 6f);
            }

            // REMOVED Line-of-sight checking! He will now continuously glide through floors and solid walls directly toward your coordinates.
            if (distanceToPlayer <= VisionRange)
            {
                transform.position = Vector3.MoveTowards(transform.position, playerTarget.transform.position, MoveSpeed * Time.deltaTime);

                if (distanceToPlayer <= CloseRangeLimit)
                {
                    ApplyCloseRangeDebuffs();
                }
                else
                {
                    ResetPlayerEffects();
                    // He can shoot at you as long as you're in range, but let's check line of sight *only* for shooting bullets
                    if (HasClearLineOfSight(playerTarget))
                    {
                        HandleRangedSniperAttack();
                    }
                }
            }
            else
            {
                ResetPlayerEffects();
            }

            if (sniperCooldown > 0) sniperCooldown -= Time.deltaTime;
        }

        private bool HasClearLineOfSight(GameObject target)
        {
            Vector3 eyePosition = transform.position + Vector3.up * 1.6f;
            Vector3 targetDirection = (target.transform.position - eyePosition).normalized;

            RaycastHit hit;
            if (Physics.Raycast(eyePosition, targetDirection, out hit, VisionRange))
            {
                if (hit.collider.gameObject.name.ToLower().Contains("player"))
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleRangedSniperAttack()
        {
            if (sniperCooldown <= 0f)
            {
                MelonLogger.Msg("Great-Grandfather has a clear sightline! BANG!");
                sniperCooldown = SniperInterval; 
            }
        }

        private void ApplyCloseRangeDebuffs()
        {
            if (mainCamera != null && mainCamera.fieldOfView > 35f)
            {
                mainCamera.fieldOfView -= Time.deltaTime * 35f; // Zoom in aggressively when he gets too close
            }
        }

        private void ResetPlayerEffects()
        {
            if (mainCamera != null && mainCamera.fieldOfView < 65f)
            {
                mainCamera.fieldOfView += Time.deltaTime * 25f;
            }
        }
    }
}