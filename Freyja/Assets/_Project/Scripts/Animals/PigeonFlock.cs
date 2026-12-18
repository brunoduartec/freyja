using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    public sealed class PigeonFlock : MonoBehaviour
    {
        [SerializeField] private GameObject pigeon;
        [SerializeField] private Vector3 center = new Vector3(371f, 8.2f, -42f);
        [SerializeField] private Vector2 radii = new Vector2(11f, 8f);
        [SerializeField, Min(1f)] private float orbitSeconds = 17f;
        [SerializeField, Min(1)] private int count = 10;

        private Transform[] birds;
        private float angle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= AddToIsland;
            SceneManager.sceneLoaded += AddToIsland;
        }

        private static void AddToIsland(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Ilha_Principal")
                return;

            var prefab = Resources.Load<PigeonFlock>("Animals/IslandPigeons");
            if (prefab == null)
                return;

            var flock = Instantiate(prefab);
            flock.name = "Pombos da ilha";
            SceneManager.MoveGameObjectToScene(flock.gameObject, scene);
        }

        private void Start()
        {
            birds = new Transform[count];
            for (int i = 0; i < birds.Length; i++)
            {
                var bird = Instantiate(pigeon, transform);
                bird.name = $"Pombo {i + 1:00}";
                birds[i] = bird.transform;
                var animator = bird.GetComponentInChildren<Animator>();
                animator.Play("Fly", 0, Mathf.Repeat(i * 0.381966f, 1f));
                animator.speed = 0.88f + (i % 4) * 0.07f;
            }
            UpdateFormation();
        }

        private void Update()
        {
            angle = Mathf.Repeat(angle + Time.deltaTime * (2f * Mathf.PI / orbitSeconds), 2f * Mathf.PI);
            UpdateFormation();
        }

        private void UpdateFormation()
        {
            for (int i = 0; i < birds.Length; i++)
            {
                float phase = angle - (i / 3) * 0.15f - (i % 3) * 0.036f;
                float lane = (i % 3 - 1) * 1.15f;
                float waver = Mathf.Sin(angle * 3f + i * 1.9f);
                float xRadius = radii.x + lane;
                float zRadius = radii.y + lane;
                float height = (i % 4 - 1.5f) * 0.34f + Mathf.Sin(phase * 2f) * 0.52f + waver * 0.17f;
                Vector3 position = center + new Vector3(Mathf.Cos(phase) * xRadius, height, Mathf.Sin(phase) * zRadius);
                Vector3 direction = new Vector3(-Mathf.Sin(phase) * xRadius,
                    Mathf.Cos(phase * 2f) * 1.04f + Mathf.Cos(angle * 3f + i * 1.9f) * 0.51f,
                    Mathf.Cos(phase) * zRadius);
                Quaternion rotation = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, 0f, -(15f + waver * 5f));
                birds[i].SetPositionAndRotation(position, rotation);
            }
        }
    }
}
