using System;
using UnityEngine;

public class TileController : MonoBehaviour
{
    [SerializeField]
    private GameObject Cross;

    [SerializeField]
    private GameObject Cicle;

    private enum TileState
    {
        Empty,
        Cross,
        Cicle
    };

    private TileState m_TileState = TileState.Empty;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        OnSetValue((int)m_TileState);
    }

    // Update is called once per frame
    public void OnSetValue(int value)
    {
        m_TileState = (TileState)value;
        switch (m_TileState)
        {
            case TileState.Empty:
                Cross.SetActive(false);
                Cicle.SetActive(false);
                break;
            case TileState.Cross:
                Cross.SetActive(true);
                Cicle.SetActive(false);
                break;
            case TileState.Cicle:
                Cross.SetActive(false);
                Cicle.SetActive(true);
                break;
        }
        
    }
}
