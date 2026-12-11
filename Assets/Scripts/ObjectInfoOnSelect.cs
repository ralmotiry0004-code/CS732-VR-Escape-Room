
using UnityEngine;

public class ObjectInfoOnSelect : MonoBehaviour
{
    [TextArea]
    public string information = "This is an interactive object.";

    public void OnDesktopSelect()
    {
        Debug.Log(information);
    }
}
