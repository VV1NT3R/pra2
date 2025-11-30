using System;
using UnityEngine;


[RequireComponent(typeof(Rigidbody))]
public class Kykyryza : MonoBehaviour
{
    [SerializeField] private Transform _wingCP;

    [Header("Плотность воздуха")]
    [SerializeField] private float _airDensity = 1.225f;

    [Header("Аэродиномические характеристики крыла")]
    [SerializeField] private float _wingArea = 1.5f;
    [SerializeField] private float _wingAspect = 8.0f;

    [SerializeField] private float _wingCDD = 0.02f;

    [SerializeField] private float _wingClaplha = 5.5f;

    private Rigidbody _rigidbody;


    private Vector3 _vPoint;
    private Vector3 _worldVelocity;
    private float _speadMS;
    private float _alphaRad;

    private float _cl, _cd, _qDyn, _lMag, _dMag, _qlidek;
    private bool IsGround;
    private float _startPosition;

    private JetEngine _jetEngine;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_jetEngine == null)
        {
            _jetEngine = GetComponent<JetEngine>();
        }
    }


    private void FixedUpdate()
    {
        if (transform.position.y - 0.5f > _startPosition && IsGround)
        {
            //_wingCP.localEulerAngles = new Vector3(0, 180, 0);
        }

        _vPoint = _rigidbody.GetPointVelocity(_wingCP.position);
        _speadMS = _vPoint.magnitude;

        Vector3 flowDir = (-_vPoint).normalized;
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;
        Vector3 ySpan = _wingCP.right;


        float flowX = Vector3.Dot(lhs: flowDir, rhs: xChord);
        float flowZ = Vector3.Dot(lhs: flowDir, rhs: zUP);
        _alphaRad = Mathf.Atan2(y: flowZ, flowX);

        _cl = _wingClaplha * _alphaRad;
        _cd = _wingCDD + _cl * _cl / (Mathf.PI * _wingAspect * 0.85f);

        _qlidek = _cd > 0.001f ? _cl / _cd : 0.0f;


        _qDyn = 0.5f * _airDensity * _speadMS * _speadMS;
        _lMag = _qDyn * _wingArea * _cl;
        _dMag = _qDyn * _wingArea * _cd;


        Vector3 Ddir = -flowDir;


        Vector3 liftDir = Vector3.Cross(lhs: flowDir, rhs: ySpan);
        liftDir.Normalize();


        Vector3 L = _lMag * liftDir;
        Vector3 D = _dMag * Ddir;


        _rigidbody.AddForceAtPosition(L + D, _wingCP.position, ForceMode.Force);

    }

    private void StepOne()
    {
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;

        Vector3 flowDir = _speadMS > 0 ? _worldVelocity.normalized : _wingCP.forward;


        float flowX = Vector3.Dot(lhs: flowDir, rhs: xChord);
        float flowZ = Vector3.Dot(lhs: flowDir, rhs: zUP);

        _alphaRad = Mathf.Atan2(y: flowZ, flowX);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ground"))
        {
            _startPosition = transform.position.y;
            IsGround = true;
        }
    }

    private void OnGUI()
    {
        GUIStyle headerStyle = new GUIStyle(GUI.skin.label);
        headerStyle.fontSize = 14;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.normal.textColor = Color.white;

        GUIStyle labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 12;
        labelStyle.normal.textColor = Color.white;

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = MakeTex(2, 2, new Color(0f, 0f, 0f, 0.7f)); 

        Texture2D MakeTex(int width, int height, Color col)
        {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; i++)
            {
                pix[i] = col;
            }
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }

        Rect telemetryRect = new Rect(10, 10, 320, 500);
        GUI.Box(telemetryRect, "ГЛАЙДЕР | ТЕЛЕМЕТРИЯ", boxStyle);

        GUILayout.BeginArea(new Rect(telemetryRect.x + 10, telemetryRect.y + 25, telemetryRect.width - 20, telemetryRect.height - 35));

        GUILayout.Label("ПОЛЕТНЫЕ ДАННЫЕ", headerStyle);
        DrawValue("Скорость", $"{_speadMS:F1} м/с", $" ({(int)(_speadMS * 3.6f)} км/ч)", labelStyle);
        DrawValue("Высота", $"{transform.position.y:F1} м", "", labelStyle);
        DrawValue("Вертикальная скорость", $"{_rigidbody.linearVelocity.y:F1} м/с", "", labelStyle);

        GUILayout.Space(10);

        GUILayout.Label("АЭРОДИНАМИКА КРЫЛА", headerStyle);
        DrawValue("Угол атаки (Alpha)", $"{_alphaRad * Mathf.Rad2Deg:F1}°", "", labelStyle);
        DrawValue("Коэф. подъемной силы (Cl)", $"{_cl:F3}", "", labelStyle);
        DrawValue("Коэф. сопротивления (Cd)", $"{_cd:F4}", "", labelStyle);
        DrawValue("Аэродин. качество (K)", $"{_qlidek:F1}", "", labelStyle);
        DrawValue("Подъемная сила (L)", $"{(int)_lMag} Н", "", labelStyle);
        DrawValue("Сила сопротивления (D)", $"{(int)_dMag} Н", "", labelStyle);
        DrawValue("Динамический напор (q)", $"{(int)_qDyn} Па", "", labelStyle);

        GUILayout.Space(10);

        if (_jetEngine != null)
        {
            GUILayout.Label("СИЛОВАЯ УСТАНОВКА", headerStyle);
            DrawValue("Тяга", $"{_jetEngine._throttle01:P0}", "", labelStyle);
            DrawValue("Форсаж", $"{(_jetEngine._afterBurner ? "ВКЛЮЧЕН" : "ВЫКЛЮЧЕН")}", "", labelStyle);
            DrawValue("Сила тяги", $"{(int)_jetEngine._lastAppliedThrust} Н", "", labelStyle);
        }

        GUILayout.EndArea();

        void DrawValue(string label, string value, string suffix, GUIStyle style)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}:", style, GUILayout.Width(180));
            GUI.color = new Color(1f, 0.65f, 0f); 
            GUILayout.Label(value, style);
            GUI.color = Color.white;
            GUILayout.Label(suffix, style);
            GUILayout.EndHorizontal();
            GUI.color = Color.white;
        }

    }

}