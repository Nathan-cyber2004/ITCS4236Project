using UnityEngine;
using System.Collections.Generic;

public class KillerDollAI : MonoBehaviour
{
    // AI States
    public enum AIState 
    { 
        Patrol, 
        Investigate, 
        Chase 
    }

    [Header("AI Settings")]
    public AIState currentState = AIState.Patrol; // Start in Patrol mode
    public Transform player;
    public float moveSpeed = 3f;
    public float chaseSpeed = 5f;
    public float sightRange = 15f; 
    public bool isPlayerDead = false;

    [Header("Noise / Investigate Settings")]
    public float hearingRange = 12f;
    public float investigateArrivalDistance = 1.2f;
    public float maxInvestigateTime = 5f;

    [Header("Breadcrumb Settings")]
     public Transform[] breadcrumbs; 
    private Transform currentBreadcrumb;
    private Transform lastBreadcrumb; 

    public Animator animator;
    public AudioSource jumpscareAudio;

    private Vector3 targetLocation;
    private Rigidbody rb;
    private float investigateTimer = 0f;

    void Start()
    {
        rb = GetComponentInParent<Rigidbody>();
        // Pick a starting breadcrumb she can clearly see
        PickNextBreadcrumb();
    }

    void FixedUpdate()
    {
        // Decision Tree for AI States
        switch (currentState)
        {
            case AIState.Patrol:
                UpdatePatrolState();
                break;
            case AIState.Investigate:
                UpdateInvestigateState();
                break;
            case AIState.Chase:
                UpdateChaseState();
                break;
        }
    }

    // Called when an interactable is used
    public void HearNoise(Vector3 noisePosition)
    {
        if (isPlayerDead || currentState == AIState.Chase)
            return;

        float distanceToNoise = Vector3.Distance(transform.position, noisePosition);
        if (distanceToNoise > hearingRange)
            return;

        Transform closestBreadcrumb = GetClosestBreadcrumbTo(noisePosition);
        if (closestBreadcrumb != null)
        {
            lastBreadcrumb = currentBreadcrumb;
            currentBreadcrumb = closestBreadcrumb;
            targetLocation = closestBreadcrumb.position;
            investigateTimer = 0f;
            currentState = AIState.Investigate;
        }
    }

    Transform GetClosestBreadcrumbTo(Vector3 noisePosition)
    {
        if (breadcrumbs == null || breadcrumbs.Length == 0)
            return null;

        Transform bestMatch = null;
        float bestDistanceSqr = Mathf.Infinity;

        foreach (Transform crumb in breadcrumbs)
        {
            if (crumb == null)
                continue;

            float distSqr = (crumb.position - noisePosition).sqrMagnitude;
            if (distSqr < bestDistanceSqr)
            {
                bestDistanceSqr = distSqr;
                bestMatch = crumb;
            }
        }

        return bestMatch;
    }

    // States

    void UpdatePatrolState()
    {
        if (animator != null)
        {
            animator.SetBool("isWalking", true);
        }

        // Move towards the current breadcrumb
        MoveTowards(targetLocation, moveSpeed);

        // If we reach the breadcrumb in the doorway/hallway, pick the next visible one
        Vector3 flatPos = new Vector3(transform.position.x, targetLocation.y, transform.position.z);
        if (Vector3.Distance(flatPos, targetLocation) < 1.2f)
        {
            PickNextBreadcrumb();
        }

        // Only switch to Chase if player is in range AND not hidden behind a solid wall
        if (Vector3.Distance(transform.position, player.position) <= sightRange && CanSeeTarget(player.position))
        {
            currentState = AIState.Chase;
        }
    }

    void UpdateInvestigateState()
    {
        if (animator != null)
        {
            animator.SetBool("isWalking", true);
        }
        investigateTimer += Time.fixedDeltaTime;

        MoveTowards(targetLocation, moveSpeed);

        // Resume patrolling if she reaches the breadcrumb OR the investigation timer expires
        Vector3 flatPos = new Vector3(transform.position.x, targetLocation.y, transform.position.z);
        if (Vector3.Distance(flatPos, targetLocation) <= investigateArrivalDistance || investigateTimer >= maxInvestigateTime)
        {
            investigateTimer = 0f;
            PickNextBreadcrumb();
            currentState = AIState.Patrol;
        }
    }

    void UpdateChaseState()
    {
        if (animator != null)
        {
            animator.SetBool("isWalking", true);
        }

        // Move towards the player
        MoveTowards(player.position, chaseSpeed);

        float catchDistance = 2f; 
        if (Vector3.Distance(transform.position, player.position) <= catchDistance)
        {
            TriggerJumpscare();
            return; 
        }

        // If the player is too far away or hidden behind a wall, go back to patrolling
        if (Vector3.Distance(transform.position, player.position) > sightRange * 1.5f || !CanSeeTarget(player.position))
        {
            PickNextBreadcrumb();
            currentState = AIState.Patrol;
        }
    }

    void MoveTowards(Vector3 destination, float speed)
    {
       
        Vector3 flatTarget = new Vector3(destination.x, transform.position.y, destination.z);
        transform.LookAt(flatTarget);

        Vector3 direction = (flatTarget - transform.position).normalized;
        rb.linearVelocity = new Vector3(direction.x * speed, rb.linearVelocity.y, direction.z * speed);
    }

    void PickNextBreadcrumb()
{
    if (breadcrumbs == null || breadcrumbs.Length == 0) return;

    List<Transform> visibleBreadcrumbs = new List<Transform>();

    // Find all breadcrumbs she can clearly see (excluding the one she is standing on)
    foreach (Transform crumb in breadcrumbs)
    {
        if (crumb != currentBreadcrumb && CanSeeTarget(crumb.position))
        {
            visibleBreadcrumbs.Add(crumb);
        }
    }

    
    // If she sees more than 1 option, prevent her from going back to the last breadcrumb she just came from
    if (visibleBreadcrumbs.Count > 1 && lastBreadcrumb != null)
    {
        visibleBreadcrumbs.Remove(lastBreadcrumb);
    }

   
    lastBreadcrumb = currentBreadcrumb;

    // Pick a random visible forward breadcrumb
    if (visibleBreadcrumbs.Count > 0)
    {
        currentBreadcrumb = visibleBreadcrumbs[Random.Range(0, visibleBreadcrumbs.Count)];
        targetLocation = currentBreadcrumb.position;
    }
    else
    {
        // Fallback if cornered
        currentBreadcrumb = breadcrumbs[Random.Range(0, breadcrumbs.Length)];
        targetLocation = currentBreadcrumb.position;
    }
}

    bool CanSeeTarget(Vector3 targetPos)
    {
        // Check from waist-height so floor colliders don't block the laser check
        Vector3 start = transform.position + Vector3.up * 0.5f;
        Vector3 end = new Vector3(targetPos.x, transform.position.y + 0.5f, targetPos.z);

        
        if (Physics.Linecast(start, end, out RaycastHit hit))
        {
            if (hit.transform == player || hit.transform.IsChildOf(transform))
                return true;
            return false; // Blocked by wall or furniture
        }
        return true; // Clear line of sight through the doorway
    }

    void TriggerJumpscare()
    {
        PlayerMovement playerMovement = player.GetComponentInParent<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        Rigidbody playerRigidbody = player.GetComponentInParent<Rigidbody>();
        if (playerRigidbody != null)
        {
            Vector3 velocity = playerRigidbody.linearVelocity;
            playerRigidbody.linearVelocity = new Vector3(0f, velocity.y, 0f);
        }

        // Position her in front of the player at a fixed distance (
        Transform camTransform = Camera.main.transform;
        Vector3 flatForward = new Vector3(camTransform.forward.x, 0, camTransform.forward.z).normalized;
        
        Vector3 scarePos = camTransform.position + flatForward * 1f;
        scarePos.y = transform.position.y; // Keep floor height
        transform.position = scarePos;

        // Lock her rotation directly at the player
        Vector3 lookDirection = camTransform.position - transform.position;
        lookDirection.y = 0; 
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }

        // Freeze her physics to prevent any further movement or rotation
        if (rb != null)
        {
            rb.isKinematic = true; // Instantly freezes all physics forces and stops movement/spinning
        }

        
        if (animator != null)
        {
            animator.SetTrigger("ScareTrigger");
        }

        // Play the horror scream sound effect
        if (jumpscareAudio != null)
        {
            jumpscareAudio.Play();
        }

        // Start the camera shake and end the game after a short delay
        StartCoroutine(JumpscareShakeAndEnd());
        this.enabled = false;
    }

    // Coroutine to shake the camera and end the game after a delay
    System.Collections.IEnumerator JumpscareShakeAndEnd()
    {
        float timer = 0f;
        float duration = 1.5f;
        Vector3 originalPos = transform.position;
        bool jumpscareFinished = animator == null;

        while (timer < duration || !jumpscareFinished)
        {
            transform.position = originalPos + Random.insideUnitSphere * 0.08f;
            timer += Time.deltaTime;

            if (!jumpscareFinished)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName("Jumpscare"))
                {
                    jumpscareFinished = stateInfo.normalizedTime >= 1f;
                }
                isPlayerDead = true;
            }

            yield return null;
        }

        
    }
}
