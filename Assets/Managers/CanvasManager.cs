using UnityEngine;

public class CanvasManager : MonoBehaviour
{
    public enum CanvasState
    {   
        EnterNameView,
        SearchPlayerView,
        GameStart
    }

    public static  CanvasManager Instance { get; private set; }
    private PlayerViewModel viewModel;
    private CanvasState currentState = CanvasState.EnterNameView;
    [SerializeField] private GameObject EnterNameViewPrefab;
    [SerializeField] private GameObject SearchPlayerViewPrefab;
    [SerializeField] private GameObject GameBoard;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        viewModel = GameManager.Instance.PlayerViewModel;
        viewModel.OnNameChanged += OnNameChanged;
        GameManager.Instance.OnGameStageChanged += OnGameStageChanged;
        if( Instance == null)
        {  
            Instance = this;

        } else {
            Debug.LogWarning("Multiple instances of CanvasManager detected. Destroying duplicate.");
            Destroy(gameObject);
        }
        onStateChange();
        
    }
    void OnNameChanged(string name)
    {
        if(name != "" && name != null){
            currentState = CanvasState.SearchPlayerView;
            onStateChange();
        }
    }

    void OnGameStageChanged(int stage)
    {
        if((CanvasState)stage == CanvasState.GameStart)
        {
            currentState = CanvasState.GameStart;
            onStateChange();
        }
    }
    // Update is called once per frame
    void onStateChange(string name = "")
    {
        EnterNameViewPrefab.SetActive(false);
        SearchPlayerViewPrefab.SetActive(false);
        GameBoard.SetActive(false);
        switch (currentState)
        {
            case CanvasState.EnterNameView:
                EnterNameViewPrefab.SetActive(true);
                break;
            case CanvasState.SearchPlayerView:
                SearchPlayerViewPrefab.SetActive(true);
                GameManager.Instance.FindMeAGame();
                break;
            case CanvasState.GameStart:
                GameBoard.SetActive(true);
                break;
        }
    }

    public void setCanvasState(int state)
    {
        currentState = (CanvasState)state;
        onStateChange();
    }
}
