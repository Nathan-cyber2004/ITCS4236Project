using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class KeyManager : MonoBehaviour
{
    private const int RequiredKeyCount = 3;

    private sealed class KeySpawnLocation
    {
        public Transform parent;
        public Vector3 position;
        public string name;
    }

    public static KeyManager Instance { get; private set; }

    public int CollectedKeyCount => collectedKeys.Count;
    public int RequiredKeyCountForDisplay => RequiredKeyCount;
    public bool HasAllKeys => keys.Count == RequiredKeyCount && collectedKeys.Count >= RequiredKeyCount;

    private readonly List<Transform> keys = new List<Transform>();
    private readonly HashSet<Transform> collectedKeys = new HashSet<Transform>();
    private GameManager gameManager;
    private TMP_Text keysFoundText;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        GameObject counterObject = GameObject.Find("KeysFoundText");
        if (counterObject == null)
        {
            Debug.LogError("KeyManager could not find the KeysFoundText UI object.", this);
        }
        else
        {
            keysFoundText = counterObject.GetComponent<TMP_Text>();
            if (keysFoundText == null)
            {
                Debug.LogError("KeysFoundText must have a TextMeshPro text component.", counterObject);
            }
            else
            {
                UpdateKeysFoundText();
            }
        }

        InitializeKeys();
    }

    public bool IsKey(Transform candidate)
    {
        Transform key = FindKey(candidate);
        return key != null && !collectedKeys.Contains(key);
    }

    public bool CollectKey(Transform candidate)
    {
        Transform key = FindKey(candidate);
        if (key == null || !collectedKeys.Add(key))
        {
            return false;
        }

        key.gameObject.SetActive(false);
        UpdateKeysFoundText();
        return true;
    }

    private void InitializeKeys()
    {
        gameManager = FindFirstObjectByType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogError("KeyManager requires a GameManager in the scene.", this);
            return;
        }

        List<Transform> spawnPoints = new List<Transform>();
        List<Transform> sceneTransforms = new List<Transform>(
            FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        for (int i = 0; i < sceneTransforms.Count; i++)
        {
            if (sceneTransforms[i].name == "PossibleKeySpawn")
            {
                spawnPoints.Add(sceneTransforms[i]);
            }
        }

        if (spawnPoints.Count < RequiredKeyCount)
        {
            Debug.LogError(
                "KeyManager requires at least three PossibleKeySpawn objects in the scene.",
                this);
            return;
        }

        for (int i = 1; i <= RequiredKeyCount; i++)
        {
            Transform key = null;
            for (int transformIndex = 0; transformIndex < sceneTransforms.Count; transformIndex++)
            {
                if (sceneTransforms[transformIndex].name == "Key" + i)
                {
                    key = sceneTransforms[transformIndex];
                    break;
                }
            }

            if (key == null)
            {
                Debug.LogError("KeyManager could not find Key" + i + " in the scene.", this);
                keys.Clear();
                return;
            }

            keys.Add(key);
        }

        List<KeySpawnLocation> spawnLocations = new List<KeySpawnLocation>(spawnPoints.Count);
        for (int i = 0; i < spawnPoints.Count; i++)
        {
            spawnLocations.Add(new KeySpawnLocation
            {
                parent = spawnPoints[i].parent,
                position = spawnPoints[i].position,
                name = GetSpawnPath(spawnPoints[i])
            });
        }

        for (int i = spawnLocations.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            KeySpawnLocation location = spawnLocations[i];
            spawnLocations[i] = spawnLocations[swapIndex];
            spawnLocations[swapIndex] = location;
        }

        for (int i = 0; i < keys.Count; i++)
        {
            Transform key = keys[i];
            KeySpawnLocation location = spawnLocations[i];
            // Keep the key under the same moving drawer transform as its marker.
            key.SetParent(location.parent, true);
            PlaceKeyVisualAt(key, location.position);
            EnsureKeyCollider(key.gameObject);
            KeepKeyInPlace(key);
            Debug.Log($"Placed {key.name} at PossibleKeySpawn '{location.name}' ({location.position}).", key);
        }
    }

    private static void PlaceKeyVisualAt(Transform key, Vector3 targetPosition)
    {
        Renderer[] renderers = key.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            key.position = targetPosition;
            return;
        }

        Bounds visualBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            visualBounds.Encapsulate(renderers[i].bounds);
        }

        // The scene keys have child meshes offset from their root transforms.
        // Compensate for that offset so the visible key, not only its root, lands
        // on the spawn marker.
        Vector3 visualOffset = visualBounds.center - key.position;
        key.position = targetPosition - visualOffset;
    }

    private static string GetSpawnPath(Transform spawnPoint)
    {
        string path = spawnPoint.name;
        Transform parent = spawnPoint.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }

        return path;
    }

    private static void EnsureKeyCollider(GameObject keyObject)
    {
        BoxCollider keyCollider = keyObject.GetComponent<BoxCollider>();
        if (keyCollider == null)
        {
            keyCollider = keyObject.AddComponent<BoxCollider>();
        }

        Renderer[] renderers = keyObject.GetComponentsInChildren<Renderer>();
        bool hasBounds = false;
        Vector3 minimum = Vector3.zero;
        Vector3 maximum = Vector3.zero;

        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            for (int x = 0; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    for (int z = 0; z <= 1; z++)
                    {
                        Vector3 worldCorner = bounds.min + Vector3.Scale(
                            bounds.size,
                            new Vector3(x, y, z));
                        Vector3 localCorner = keyObject.transform.InverseTransformPoint(worldCorner);
                        minimum = hasBounds ? Vector3.Min(minimum, localCorner) : localCorner;
                        maximum = hasBounds ? Vector3.Max(maximum, localCorner) : localCorner;
                        hasBounds = true;
                    }
                }
            }
        }

        if (hasBounds)
        {
            keyCollider.center = (minimum + maximum) * 0.5f;
            keyCollider.size = maximum - minimum;
        }

        Vector3 worldScale = keyObject.transform.lossyScale;
        Vector3 minimumSize = new Vector3(
            0.15f / Mathf.Max(Mathf.Abs(worldScale.x), 0.0001f),
            0.15f / Mathf.Max(Mathf.Abs(worldScale.y), 0.0001f),
            0.15f / Mathf.Max(Mathf.Abs(worldScale.z), 0.0001f));
        keyCollider.size = Vector3.Max(keyCollider.size, minimumSize);
        keyCollider.isTrigger = true;
        keyCollider.enabled = true;
    }

    private static void KeepKeyInPlace(Transform key)
    {
        Rigidbody keyBody = key.GetComponent<Rigidbody>();
        if (keyBody == null)
        {
            return;
        }

        keyBody.linearVelocity = Vector3.zero;
        keyBody.angularVelocity = Vector3.zero;
        keyBody.useGravity = false;
        keyBody.isKinematic = true;
    }

    private Transform FindKey(Transform candidate)
    {
        while (candidate != null)
        {
            if (keys.Contains(candidate))
            {
                return candidate;
            }

            candidate = candidate.parent;
        }

        return null;
    }

    private void UpdateKeysFoundText()
    {
        if (keysFoundText != null)
        {
            keysFoundText.text = "Keys Found " + collectedKeys.Count + "/" + RequiredKeyCount;
        }
    }
}
