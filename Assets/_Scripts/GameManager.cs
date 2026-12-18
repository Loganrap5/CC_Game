using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using FMODUnity;


public class GameManager : MonoBehaviour
{
    //For now and for testing, the game will just simply have you choose a certain item.

    public Transform carSpawnPoint;

    public Transform windowLocation;

    public Transform carEndPoint;

    public List<Item> masterItemList = new List<Item>();

    [Header("Cars")]
    [Tooltip("Car prefabs that can show up. Picked at random, but never the same one twice in a row.")]
    public List<Car> carPrefabs = new List<Car>();

    [Tooltip("Only used if Car Prefabs is empty.")]
    public Car car;

    private int lastCarIndex = -1;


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
    public TMP_Text orderText; //debug
    public TMP_Text carsHelpedText;

    [Header("Day Settings")]
    [Tooltip("How long after the scene starts before the first car shows up.")]
    public float firstCarDelay = 5f;

    [Tooltip("How many cars come in before the day is over.")]
    public int carsPerDay = 5;

    [Tooltip("Wait between one car leaving and the next one showing up. 0 = right away.")]
    public float timeBetweenCars = 0f;

    public int carsHelped;
    private bool dayStarted = false;

    [Header("Star Rating UI")]
    [Tooltip("The 5 star images, in order from left to right.")]
    public Image[] starImages = new Image[5];
    public Sprite fullStar;
    public Sprite halfStar;
    public Sprite emptyStar;

    //FMOD
    [Header("FMOD Sounds")]
    [SerializeField] private EventReference orderPopupSound;
    [SerializeField] private EventReference starRatingSound;

    //Points earned compared to points possible, out of 5. Rounded to the nearest half star (probably should change quarter star for more accurate scoring).
    public float StarRating
    {
        get
        {
            if (totalPointsAvailable <= 0) return 0f;

            float ratio = pointsEarned / (float)totalPointsAvailable;

            
            float stars = Mathf.Floor(ratio * 10f + 0.5f) / 2f;

            return Mathf.Clamp(stars, 0f, 5f);
        }
    }

    private void Start()
    {
        UpdateScoreText();

        //Start the day as soon as the scene loads
        StartCoroutine(DayRoutine());
    }

    // Play order popup sound
    private void PlayOrderPopupSound()
    {
        RuntimeManager.PlayOneShot(orderPopupSound);
    }

    // Play star rating sound
    private void PlayStarRatingSound()
    {
        RuntimeManager.PlayOneShot(starRatingSound);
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
        float previousRating = StarRating;

        int earned = Mathf.RoundToInt(Mathf.Clamp01(quality) * pointsPerOrder);

        totalPointsAvailable += pointsPerOrder;
        pointsEarned += earned;
        ordersCompleted++;

        Debug.Log("Order scored " + earned + "/" + pointsPerOrder + ". Running total " + pointsEarned + "/" + totalPointsAvailable + " = " + StarRating + " stars");

        UpdateScoreText();

        // Only play sound if the star rating actually changes
        if (!Mathf.Approximately(previousRating, StarRating))
        {
            PlayStarRatingSound();
        }
    }

    private void UpdateScoreText()
    {
        UpdateStars();

        if (scoreText == null) return;

        scoreText.text = "Total Score: " + StarRating.ToString("0.#") + "/5";
    }

    //Swaps each star image to full, half or empty based on the rating
    private void UpdateStars()
    {
        float rating = StarRating;

        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null)
                continue;

            //How much of this star is earned. Example - rating 3.5 gives star 4 (i = 3) a value of 0.5 so its a half star
            float starValue = rating - i;

            if (starValue >= 1f)
            {
                starImages[i].sprite = fullStar;
            }
            else if (starValue >= 0.5f)
            {
                starImages[i].sprite = halfStar;
            }
            else
            {
                starImages[i].sprite = emptyStar;
            }
        }
    }

    //Debugging
    [ContextMenu("Start Game")]
    public void StartGame()
    {
        StartCoroutine(DayRoutine());
    }

    //Runs the whole day. Waits a bit, then sends cars in one at a time until all of them are helped.
    public IEnumerator DayRoutine()
    {
        //Day already going, dont start a second one
        if (dayStarted) yield break;

        dayStarted = true;
        carsHelped = 0;
        UpdateCarsHelpedText();

        yield return new WaitForSeconds(firstCarDelay);

        for (int i = 0; i < carsPerDay; i++)
        {
            //Waits here until this car is served and gone before the next one comes
            yield return StartCoroutine(SpawnCarRoutine());

            carsHelped++;
            UpdateCarsHelpedText();

            //Small break before the next car (skipped after the last one)
            if (i < carsPerDay - 1 && timeBetweenCars > 0f)
            {
                yield return new WaitForSeconds(timeBetweenCars);
            }
        }

        //Day is done, clear the order off the screen
        if (orderText != null)
        {
            orderText.text = "";
        }

        EndDay();
    }

    private void UpdateCarsHelpedText()
    {
        if (carsHelpedText == null) return;

        carsHelpedText.text = carsHelped + "/" + carsPerDay + " cars helped";
    }

    private void EndDay()
    {
        Debug.Log("Day over! " + carsHelped + " cars helped. Final rating: " + StarRating + " stars");
    }

    //Picks a random car from Car Prefabs, skipping whichever one came last
    private Car PickCarPrefab()
    {
        //No list set up, use the single car
        if (carPrefabs.Count == 0) return car;

        //Only one option so it has to repeat
        if (carPrefabs.Count == 1)
        {
            lastCarIndex = 0;
            return carPrefabs[0];
        }

        int index;

        if (lastCarIndex < 0)
        {
            //First car of the day, anything goes
            index = Random.Range(0, carPrefabs.Count);
        }
        else
        {
            //Pick from every car except the last one.
            //Roll one less than the total, then skip over the last cars spot
            index = Random.Range(0, carPrefabs.Count - 1);

            if (index >= lastCarIndex)
            {
                index++;
            }
        }

        lastCarIndex = index;

        //Empty slot in the list, fall back to the single car
        if (carPrefabs[index] == null) return car;

        return carPrefabs[index];
    }

    //Simple car loop
    public IEnumerator SpawnCarRoutine()
    {
        //First spawn car
        Quaternion spawnRotation = Quaternion.Euler(0f, 90f, 0f);
        Car _car = Instantiate(PickCarPrefab(), carSpawnPoint.position, spawnRotation);

        //Give the car a reference so it can send its score back here
        _car.manager = this;

        //Pick a random order for this car
        if (possibleOrders.Count > 0)
        {
            _car.order = possibleOrders[Random.Range(0, possibleOrders.Count)];
        }

        //Show the order on screen
        if (orderText != null && _car.order != null)
        {
            orderText.text = _car.order.Describe();

            // Play popup sound
            PlayOrderPopupSound();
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
