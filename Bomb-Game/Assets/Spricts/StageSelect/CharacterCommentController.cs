using UnityEngine;
using UnityEngine.UI;

public class CharacterCommentController : MonoBehaviour
{
    public GameObject panel;
    public Image character;
    public Image comment;

    public Sprite[] characters;
    public Sprite[] comments;

    public void ShowComment(int index)
    {
        panel.SetActive(true);
        character.sprite = characters[index];
        comment.sprite = comments[index];
    }
}
