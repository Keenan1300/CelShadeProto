
using Unity.Mathematics;
//using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Splines;
//using static UnityEngine.LightAnchor;

public class PlayerGrind : MonoBehaviour
{
    [Header ("Test")]
    public float progress;

    //SFX
    public AudioClip Grind;
    public AudioClip Wallburn;
    public AudioSource SFX;

    public bool OnWall;

    [Header("Grind Data")]
    public UnityEvent EnterGrindingEvent;
    public UnityEvent ResetFreelookCam;
    public UnityEvent ExitGrindingEvent;

    //so the player can collect graf cans while on rail
    public Collider GrindGrafCollector;
    public bool onRail;

    public float GrindSpeed = 10f;
    public float HeightOffset = 1.0f;
    public float LerpSpeed = 10f;

    private float elapsedTime;
    private float totalRailDuration; // How long it takes to finish the rail at GrindSpeed

    [Header("Scripts")]
    Rigidbody PlayerRB;
    public RailScript CurrentRailScript;
    PlayerController PlayerControl;
    CapsuleCollider Colliding;

    //try not to touch this :)
    public GameObject PlayerMesh;

    float GrindTurning;
    public GameObject PlayerRotAxis;
    public bool ForwardOrient;


    [Header("Jumping off pole hieght")]
    public float EjectForce;
    public float ForwardForce;
    public float ThrowForce;

    public float DefaultJumpBufferTime;


    public float JumpoffHeight;
    public bool JumpCooldown;

    private Quaternion targetRotation;

    private Vector3 moveDir;

    void Start()
    {
        //players not grinding right now
        GrindGrafCollector.enabled = false;

        SFX = GetComponent<AudioSource>();
        PlayerRB = GetComponent<Rigidbody>();
        Colliding = GetComponent<CapsuleCollider>();
        PlayerControl = GetComponent<PlayerController>();
    }

    public void InterpretJump(InputAction.CallbackContext context)
    {
        if (context.started && onRail)
        {
            JumpOffRail(transform.forward);
        }
    }

    private void FixedUpdate()
    {
        float HorizontalInput = Input.GetAxisRaw("Horizontal");


        if (onRail)
        {
            //GrindGrafCollector.enabled = true;

            //Uhh, Ignore this ugly code down here, wanna add a lean in for grinds so this will be needed later :/

            //rotation math -

            //Vector3 currentEuler = PlayerRotAxis.transform.rotation.eulerAngles;
            //PlayerRotAxis.transform.rotation = Quaternion.Euler(currentEuler.x, currentEuler.y, HorizontalInput * -90 * (Time.deltaTime * 10));


            //Wall jump logic
            if (CurrentRailScript.IsWall && Input.GetKey(KeyCode.Space) && JumpCooldown)
            {
                //Avoiding Grind Air addition as there's too much maneuverability options 

                //PlayerControl.AirTime = PlayerControl.AirTimeGrind;
                //transform.position += transform.up * 10f;

               JumpOffRail(PlayerRotAxis.transform.forward + (PlayerRotAxis.transform.right * HorizontalInput)  * 1f );
                
                return;
            }

            //Rail Jump logic 
            if (CurrentRailScript.IsWall == false && HorizontalInput != 0 && Input.GetKey(KeyCode.Space) && JumpCooldown)
            {
                PlayerControl.GrindAir = true;

                PlayerControl.AirTime = PlayerControl.AirTimeGrind;
                transform.position += transform.up * 10f;


                if (CurrentRailScript.ForwardOrient) JumpOffRail(PlayerRotAxis.transform.forward * HorizontalInput *1f);
                else if (CurrentRailScript.ForwardOrient == false) JumpOffRail(PlayerRotAxis.transform.forward * HorizontalInput * -1f);

                return;


            }
            else
            {
                if (CurrentRailScript.IsWall == false && HorizontalInput == 0 && Input.GetKey(KeyCode.Space) && JumpCooldown)
                {
                    PlayerControl.GrindAir = true;
                    PlayerControl.AirTime = PlayerControl.AirTimeGrind;


                    transform.position += transform.up * 10f;
                    Debug.Log("Jump w/ not horizontal");
                   JumpOffRail(PlayerRotAxis.transform.forward * (ForwardForce * 3));
                  
                    return;
                }
                else
                {
                    // GrindPlayerAlongRail();
                }
            }


            //animation protocols
           
            PlayerControl.GrindAir = false;
            if (CurrentRailScript.IsWall)
            {
                if (CurrentRailScript.ForwardOrient)
                {
                    PlayerControl.WallGrindR = true;
                    PlayerControl.WallGrindL = false;
                }
                else if (CurrentRailScript.ForwardOrient == false)
                {
                    PlayerControl.WallGrindR = false;
                    PlayerControl.WallGrindL = true;
                }


            }
            else
            {
                PlayerControl.RailGrind = true;
            }


            GrindPlayerAlongRail();

        }
    }

    void GrindPlayerAlongRail()
    {


        //if (CurrentRailScript == null || !onRail)
        //{
        //    //Reset anim
        //    PlayerControl.WallGrindR = false;
        //    PlayerControl.WallGrindL = false;

        //    PlayerControl.RailGrind = false;
        //    return;
        //}

        // 1. Calculate Progress (0 to 1)
        
        progress = elapsedTime / totalRailDuration;

        


        // 2. Check if we've reached the end of the rail
        //Fixed player entry bug.. Progress needs buffer or else player may enter at -0.10001f etc
        if (progress < -0.1f || progress > 1.1f)
        {
            
            if (CurrentRailScript.IsWall == false)
            {
               // Player is grinding on rail;
                ThrowOffRail(PlayerRotAxis.transform.forward * ThrowForce + (PlayerRotAxis.transform.up * 2f));
            }
            else
            {


                Vector3 JumpDirection = CurrentRailScript.ForwardOrient ? -PlayerRotAxis.transform.right : PlayerRotAxis.transform.right;
      
                ThrowOffRail(JumpDirection);
                //ThrowOffRail(CurrentRailScript.PointA.transform.forward);
            }

            return;
        }

        // 3. Evaluate Spline Position and Rotation
        // We use the spline's local evaluation and convert to world space via the RailScript
        SplineUtility.Evaluate(CurrentRailScript.RailSp.Spline, progress, out float3 localPos, out float3 localForward, out float3 localUp);

        Vector3 worldPos = CurrentRailScript.ConvertLocaltoWorld(localPos);
        //Vector3 worldUp = CurrentRailScript.ConvertLocaltoWorldDirection(localUp);
        Vector3 worldUp = CurrentRailScript.PointA.up;
        Vector3 worldForward = CurrentRailScript.ConvertLocaltoWorldDirection(localForward);

        Vector3 targetPos = worldPos + (worldUp * HeightOffset);

        PlayerRB.MovePosition(Vector3.Lerp(transform.position, targetPos, Time.fixedDeltaTime * LerpSpeed));



        // 4. Update Position
        // Set position directly to the rail point + offset
        transform.position = Vector3.Lerp(transform.position, worldPos + (worldUp * HeightOffset), Time.deltaTime * LerpSpeed);

        // 5. Update Rotation
        // Face the direction of travel (ForwardOrient accounts for the 2-way logic)
        Vector3 moveDir = CurrentRailScript.ForwardOrient ? worldForward : -worldForward;
        Quaternion targetRotation = Quaternion.LookRotation(moveDir, worldUp);


        //PlayerRotAxis.transform.rotation = targetRotation;
        PlayerRotAxis.transform.rotation = Quaternion.Slerp(PlayerRotAxis.transform.rotation, targetRotation, Time.fixedDeltaTime * LerpSpeed);






        //Remember:
        //Rotation should be applied to player mesh
        //Position should be on the script agent.


        // 6. Increment/Decrement Time based on direction
        if (CurrentRailScript.ForwardOrient)
            elapsedTime += Time.deltaTime;
        else
            elapsedTime -= Time.deltaTime;



    }

    private void OnCollisionStay(Collision hit)
    {


        if (hit.gameObject.CompareTag("Rail") && !onRail)
        {
            CurrentRailScript = hit.transform.root.gameObject.GetComponent<RailScript>();
            if (CurrentRailScript == null) return;
          

            EnterRail();

        }


    }

    public void EnterRail()
    {
        PlayerControl.gravitytimer = 0;
        GrindGrafCollector.enabled = true;

        EnterGrindingEvent.Invoke();
        GetComponent<Collider>().enabled = false;

        //PlayerControl.JumpCooldown = 0f;


        JumpBuffer(0.5f);
        onRail = true;
        PlayerRB.isKinematic = true;


        // Calculate how long the grind lasts based on speed
        totalRailDuration = CurrentRailScript.RailLength / GrindSpeed;

        // Find where on the rail we are starting
        Vector3 splinePoint;
        float normalizedTime = CurrentRailScript.CalculateTargetRailPoint(transform.position, out splinePoint);

        //Put player aligned to rail
        Vector3 Startpos = transform.position;
        Startpos.x = splinePoint.x;
        Startpos.y = splinePoint.y + HeightOffset;
        transform.position = Startpos;

        // Set our elapsed time relative to the total duration
        elapsedTime = totalRailDuration * normalizedTime;

        // Determine if we are facing with or against the spline direction
        SplineUtility.Evaluate(CurrentRailScript.RailSp.Spline, normalizedTime, out _, out float3 localForward, out _);
        Vector3 worldForward = CurrentRailScript.ConvertLocaltoWorldDirection(localForward);

        //Calc using player forward
        CurrentRailScript.CalcDirection(worldForward, PlayerControl.PlayerRotAxis.transform.forward);
        
       
       
        PlayerRotAxis.transform.rotation = Quaternion.LookRotation(worldForward);


        //Animation stuff

        //Is this wall? DIRECTIONAL LOGII
        if (CurrentRailScript.IsWall)
        {
            //Bool talks with cam holder
            OnWall = true;

            //SFX
            SFX.clip = Wallburn;
            SFX.Play();

            //Animation stuff
            if (CurrentRailScript.ForwardOrient)
            {
                PlayerControl.WallGrindR = true;
                PlayerControl.WallGrindL = false;
            }
            else if (CurrentRailScript.ForwardOrient == false)
            {
                PlayerControl.WallGrindR = false;
                PlayerControl.WallGrindL = true;
            }


        }

        // Is this rail?
        if (CurrentRailScript.IsWall == false)
        {
            OnWall = false;
            //SFX
            SFX.clip = Grind;
            SFX.Play();

            PlayerControl.RailGrind = true;
        }

    }

    void JumpOffRail(Vector3 JumpDirection)
    {
        GrindGrafCollector.enabled = false;

       
        JumpBuffer(DefaultJumpBufferTime);
        // Add an upward burst for the jump
        ExitGrindingEvent.Invoke();
        ResetFreelookCam.Invoke();

        OnWall = false;
        onRail = false;
        PlayerRB.isKinematic = false;


        

        //Turn on player physics on exit
        GetComponent<Collider>().enabled = true;

        //Reset Rotation
        Vector3 currentEuler = PlayerRotAxis.transform.rotation.eulerAngles;
        PlayerRotAxis.transform.rotation = Quaternion.Euler(0, currentEuler.y, 0);


        //Important distinciton: If the player jumps from a wall they will move right of its orient. If rail, more freedom applies.
        if (CurrentRailScript.IsWall) 
        { 
            JumpDirection = CurrentRailScript.ForwardOrient? -PlayerRotAxis.transform.right : PlayerRotAxis.transform.right;
            PlayerRB.linearVelocity = JumpDirection * ForwardForce * 40;
            PlayerRB.AddForce(JumpDirection, ForceMode.Impulse);
        }

        //Rail logic.. only get grind air from railings
        if (CurrentRailScript.IsWall == false)
        {
            PlayerControl.AirTime = 0.4f;
            PlayerControl.GrindAir = true;
            PlayerRB.linearVelocity = JumpDirection * ForwardForce;
            //only affects 'up' movement
            Vector3 ejectVector = (transform.up * JumpoffHeight);
            PlayerRB.AddForce(ejectVector + JumpDirection, ForceMode.Impulse);
        }
     

        //prevent stuck bug
        CurrentRailScript.turnoffcollisions();

        CurrentRailScript = null;


        //Animation stuff
        PlayerControl.WallGrindR = false;
        PlayerControl.WallGrindL = false;
        PlayerControl.RailGrind = false;

        //Fix annoying failed entry bug
        //CurrentRailScript.ForwardOrient = !CurrentRailScript.ForwardOrient;

    }

    public void setKinematicAgain()
    {
        PlayerRB.isKinematic = false;
    }

    public void ThrowOffRail(Vector3 LeftRight)
    {
        GrindGrafCollector.enabled = false;

        Debug.Log("PlayerThrownOffRail");

        OnWall = false;
        onRail = false;
        PlayerRB.isKinematic = false;
        PlayerControl.RailGrind = false;

        Vector3 JumpoffVector = CurrentRailScript.ForwardOrient ? CurrentRailScript.transform.forward : -CurrentRailScript.transform.forward;
        Debug.Log($"{JumpoffVector} Is this zero?");

        //Turn on player physics on exit
        GetComponent<Collider>().enabled = true;



        // 1. Clear any 'spinning' forces built up during the grind
        //PlayerRB.angularVelocity = Vector3.zero;

        // 2. Straighten the player out 
        // This keeps the Y rotation (direction) but resets X and Z (tilting)
        Vector3 currentEuler = PlayerRotAxis.transform.rotation.eulerAngles;
        PlayerRotAxis.transform.rotation = Quaternion.Euler(0, currentEuler.y, 0);


        if (CurrentRailScript.IsWall) 
        {
            

            Vector3 JumpDirection = CurrentRailScript.ForwardOrient ? -PlayerRotAxis.transform.right : PlayerRotAxis.transform.right;
            PlayerRB.linearVelocity = JumpDirection * ForwardForce * 10;
            PlayerRB.AddForce(JumpDirection + (PlayerRotAxis.transform.forward * ForwardForce * 10), ForceMode.Impulse);
        }
        else 
        {
            // 3.  momentum calc
            Vector3 exitDirection = CurrentRailScript.ForwardOrient ? CurrentRailScript.transform.forward : -CurrentRailScript.transform.forward;
            PlayerRB.linearVelocity = exitDirection * GrindSpeed;

            //LeftRight = CurrentRailScript.ForwardOrient ? LeftRight : -1 * LeftRight;

            Vector3 ejectVector = (CurrentRailScript.PointA.up * JumpoffHeight);
            //Vector3 ejectVector = (Vector3.up * JumpoffHeight) + (LeftRight * EjectForce);
            //Vector3 ejectVector = (Vector3.up * JumpoffHeight) + (exitDirection * EjectForce);
            PlayerRB.AddForce(ejectVector + exitDirection * EjectForce, ForceMode.Impulse);

        }
       


        //prevent stuck bug
        CurrentRailScript.turnoffcollisions();


        //PlayerRB.AddForce(transform.up * 40f + PlayerRotAxis.transform.forward * EjectForce, ForceMode.Impulse);
        //Jump Vertical Calculation    Horizontal calculation\\
        //PlayerRB.AddForce(transform.up * 40f + transform.forward * EjectForce * PlayerControl.InputNum, ForceMode.Impulse);






        CurrentRailScript = null;

        
        //Animation stuff
        PlayerControl.WallGrindR = false;
        PlayerControl.WallGrindL = false;
        PlayerControl.RailGrind = false;


    }


    private void resetjump()
    {

        JumpCooldown = true;
        PlayerControl.JumpCooled = true;
    }

    private void JumpBuffer(float buffertime)
    {
        JumpCooldown = false;
        PlayerControl.JumpCooled = false;

        Invoke(nameof(resetjump), buffertime);
    }


}
