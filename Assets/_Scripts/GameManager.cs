using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;


public class GameManager : MonoBehaviour
{
    //For now and for testing, the game will just simply have you choose a certain item.

    public Transform carSpawnPoint;

    public Transform windowLocation;

    public Transform carEndPoint;

    public List<Item> masterItemList = new List<Item>();

    public Car car;


    [Header("Orders")]
    [Tooltip("Each car picks one of these at random. If empty, the car prefab's own order is used.")]
    public List<CustomerOrder> possibleOrders = new List<CustomerOrder>();

    [Header("Scoring Settings")]
    [Tooltip("Every stage list (GrillData) used to judge 'close' ingredients. Leave Meat_CD out.")]
    public List<GrillData> ingredientFamilies = new List<GrillData>();

    [Tooltip("Score lost per stage away from the wanted stage.")]
    [Range(0f, 1f)] public float stagePenalty = 0.35f;

    [Tooltip("Slots lost for each ingredient that doesn't belong.")]
    [Range(0f, 1f)] public float extraPenalty = 0.5f;

    [Tooltip("Max points for a perfect order. Split evenly across the wanted ingredients.")]
    public int pointsPerOrder = 100;

    [Header("Game Points")]
    public int pointsEarned;
    public int totalPointsAvailable;
    public int ordersCompleted;

    [Header("UI")]
    public TMP_Text scoreText;


    //Points earned compared to points possible, out of 5. Rounded to the nearest half star (probably should change quarter star for more accurate scoring).
    public float StarRating
    {
        get
        {
            if (totalPointsAvailable <= 0) return 0f;

            float ratio = pointsEarned / (float)totalPointsAvailable;

            //Floor(x + 0.5) always rounds .5 up. Mathf.Round rounds .5 to the nearest even number (6.5 -> 6) so dont use that
            float stars = Mathf.Floor(ratio * 10f + 0.5f) / 2f;

            return Mathf.Clamp(stars, 0f, 5f);
        }
    }

    private void Start()
    {
        UpdateScoreText();
    }

    //Gives back 0 - 1 for how close the dish is to what the customer wanted
    public float ScoreDish(List<ItemSO> wanted, List<ItemSO> madeWith)
    {
        RecipeScorer.Result scoreResult = RecipeScorer.Evaluate(wanted, madeWith, ingredientFamilies, stagePenalty, extraPenalty);

        return scoreResult.score;
    }

    //Car calls this once the food is handed over. Quality is 0 - 1
    public void RecordOrder(float quality)
    {
        int earned = Mathf.RoundToInt(Mathf.Clamp01(quality) * pointsPerOrder);

        totalPointsAvailable += pointsPerOrder;
        pointsEarned += earned;
        ordersCompleted++;

        Debug.Log("Order scored " + earned + "/" + pointsPerOrder + ". Running total " + pointsEarned + "/" + totalPointsAvailable + " = " + StarRating + " stars");

        UpdateScoreText();
    }

    private void UpdateScoreText()
    {
        if (scoreText == null) return;

        scoreText.text = "Total Score: " + StarRating.ToString("0.#") + "/5";
    }

    //Debugging
    [ContextMenu("Start Game")]
    public void StartGame()
    {
        StartCoroutine(SpawnCarRoutine());
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.gameObject.CompareTag("Player"))
        {
            StartGame();
        }
    }

    //Simple car loop
    public IEnumerator SpawnCarRoutine()
    {
        //First spawn car
        Quaternion spawnRotation = Quaternion.Euler(0f, 90f, 0f);
        Car _car = Instantiate(car, carSpawnPoint.position, spawnRotation);

        //Give the car a reference so it can send its score back here
        _car.manager = this;

        //Pick a random order for this car
        if (possibleOrders.Count > 0)
        {
            _car.order = possibleOrders[Random.Range(0, possibleOrders.Count)];
        }

        if (_car.order != null)
        {
            Debug.Log("New order: " + _car.order.Describe());
        }
        else
        {
            Debug.Log("New order: none");
        }

        //Move car towards window location
        _car.MoveCar(windowLocation);

        while(true)
        {
            if(_car.foodDelivered)
            {
                Debug.Log("Food delivered to car!");

                //Allow player to see NPC Animation (happy / bad)
                yield return new WaitForSeconds(3f);

                //Move car away from window after food is deliviered
                _car.MoveCar(carEndPoint);

                //Move car away from window - and WAIT until its fully away before starting next car.
                yield return new WaitUntil(() => Vector3.Distance(_car.transform.position, carEndPoint.transform.position) < 0.1f);

                //Then destroy car
                Destroy(_car.gameObject);

                //Then end CoRoutine
                yield break;
            }

            yield return null;
        }

    }

}
