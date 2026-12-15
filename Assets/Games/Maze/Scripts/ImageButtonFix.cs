using UnityEngine;
using UnityEngine.EventSystems;

// Pasang di tombol bergambar (Image + Button, Transition = Sprite Swap).
// Tanpa ini, setelah diklik tombol tetap berstatus "Selected" sehingga sprite hover tidak muncul lagi.
public class ImageButtonFix : MonoBehaviour, IPointerUpHandler
{
    public void OnPointerUp(PointerEventData eventData)
    {
        // lepas seleksi: tombol kembali merespons hover/pressed seperti biasa
        EventSystem.current.SetSelectedGameObject(null);
    }
}
