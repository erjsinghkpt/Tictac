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
        int playerId = GameManager.Instance.AddTileToBoard(tileId);
        if(playerId != 0)
        {
            int indx = tileId - 1;
            GameObject newTile =  GameObject.Instantiate(TilePrefab, Tiles[indx].transform);
            newTile.GetComponent<TileController>().OnSetValue(playerId);
            Debug.Log($"Added Tile at {tileId}");
        } else
        {
            Debug.Log("Tile Alread Present");
        }
    }
}
