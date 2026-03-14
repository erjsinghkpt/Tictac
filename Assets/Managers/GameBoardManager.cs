using UnityEngine;
using UnityEngine.UI;


public class GameBoardManager : MonoBehaviour
{
    [SerializeField]
    GameObject[] Tiles;

    [SerializeField]
    GameObject TilePrefab;
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private Button[] placeTileOn;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void AddTile( int tileId )
    {
        Debug.Log("Adding tile: " + tileId);
        
    }
}
