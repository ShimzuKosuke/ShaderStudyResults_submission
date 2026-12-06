using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;

public class SimplePlayer : MonoBehaviour
{
    [SerializeField] 
    private float speed = 5.0f;

    [SerializeField]
    CustomRenderTexture crtH;

    [SerializeField]
    CustomRenderTextureUpdateZone[] updateZones = new CustomRenderTextureUpdateZone[1];

    [SerializeField]
    float updateDistance = 0.1f;

    private Vector3 characterPos = Vector3.zero;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        characterPos = transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
        {
            Debug.Log("keyboard is null");
            return;
        }
        Vector3 move = Vector3.zero;
        if (keyboard.wKey.isPressed) { move += Vector3.forward; }
        if (keyboard.sKey.isPressed) { move -= Vector3.forward; }
        if (keyboard.aKey.isPressed) { move -= Vector3.right; }
        if (keyboard.dKey.isPressed) { move += Vector3.right; }
        transform.Translate(move * speed * Time.deltaTime);


        //プレイヤーの座標が更新距離以上動いていればテクスチャも更新
        if (Vector3.Distance(characterPos, transform.position) > updateDistance)
        {
            Ray ray = new Ray();
            ray.origin = transform.position;
            ray.direction = Vector3.down;

            raycast(ray);

            characterPos = transform.position;
        }

        if (keyboard.backspaceKey.wasPressedThisFrame)
        {
            //初期化(描画)
            crtH.Initialize();
            //Debug.Log("Initialize : ");
        }
    }

    void raycast(Ray ray)
    {
        //足跡を付けるオブジェクトのレイヤー
        int layerMask = LayerMask.NameToLayer("Ground");
        //レイと3Dのオブジェクト(コライダー)との衝突を調べる
        bool hit = Physics.Raycast(ray, out RaycastHit hitInfo, layerMask);

        //衝突があれば、ポリゴンのUV座標を取得する
        if (hit == true)
        {
            updateTexture(hitInfo.textureCoord);
        }
    }

    void updateTexture(Vector2 uv)
    {
        //Debug.Log("updateTexture : " + uv);
        //クリック座標のUVをUpdateZoneの中心に設定(V値は反転)
        updateZones[0].updateZoneCenter = uv;
        updateZones[0].updateZoneCenter.y = 1.0f - uv.y;
        updateZones[0].updateZoneSize.x = 0.02f;
        updateZones[0].updateZoneSize.y = 0.02f;
        //CustomRenderTextureにUpdateZoneを設定
        crtH.SetUpdateZones(updateZones);
        //更新(描画)
        crtH.Update();
    }
}
