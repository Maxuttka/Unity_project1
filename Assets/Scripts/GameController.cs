using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public enum Phase { Setup, PvPPlacement, Running, Paused, Finished }
public class GameController : MonoBehaviour
{
    public Board board;
    public Camera mainCam;
    [Header("UI")]
    public Button playBtn, stepBtn, clearBtn, randomBtn;
    public Slider speedSlider, densitySlider;
    public Toggle pvpToggle;
    public TMP_Text speedLabel, scoreWhite, scoreBlue, phaseLabel, genLabel;
    [Header("PvP")]
    public int seedsPerPlayer = 10;
    Phase phase = Phase.Setup;
    float Delay => Mathf.Lerp(0.02f, 0.6f, 1f - (speedSlider ? speedSlider.value : 0.7f));
    int generation = 0;
    int whiteScore = 0, blueScore = 0;
    Owner activeOwner = Owner.White;
    int whitePlaced = 0, bluePlaced = 0;
    Coroutine loop;
    HashSet<string> seenStates = null;
    void Start()
    {
        if (mainCam == null) mainCam = Camera.main;
        board.Build();
        HookUI();
        bool pvp = (pvpToggle && pvpToggle.isOn);
        phase = pvp ? Phase.PvPPlacement : Phase.Setup;
        activeOwner = Owner.White;
        whitePlaced = bluePlaced = 0;
        UpdateUI();
    }
    void HookUI()
    {
        if (playBtn)   playBtn.onClick.AddListener(TogglePlayPause);
        if (stepBtn)   stepBtn.onClick.AddListener(StepOnce);
        if (clearBtn)  clearBtn.onClick.AddListener(ClearBoard);
        if (randomBtn) randomBtn.onClick.AddListener(RandomizeBoard);
        if (speedSlider)
        {
            speedSlider.onValueChanged.AddListener(_ =>
            {
                if (speedLabel) speedLabel.text = $"{1f/Delay:0.0} gen/s";
            });
            if (speedLabel) speedLabel.text = $"{1f/Delay:0.0} gen/s";
        }
        if (pvpToggle) pvpToggle.onValueChanged.AddListener(PvPToggled);
    }
    void PvPToggled(bool on)
    {
        phase = on ? Phase.PvPPlacement : Phase.Setup;
        whitePlaced = bluePlaced = 0; activeOwner = Owner.White;
        seenStates = null;
        UpdateUI();
    }
    void TogglePlayPause()
    {
        if (phase == Phase.Finished) return;
        if (phase == Phase.Running) Pause();
        else StartRun();
    }
    void StartRun()
    {
        if (loop != null) StopCoroutine(loop);
        seenStates = new HashSet<string>(1024);
        seenStates.Add(ComputeStateKey());
        loop = StartCoroutine(RunLoop());
        phase = Phase.Running; UpdateUI();
    }
    void Pause()
    {
        if (loop != null) StopCoroutine(loop);
        loop = null;
        if (phase != Phase.Finished) phase = Phase.Paused;
        UpdateUI();
    }
    IEnumerator RunLoop()
    {
        while (true)
        {
            StepOnce();
            if (phase == Phase.Finished || phase == Phase.Paused) yield break;
            yield return new WaitForSeconds(Delay);
        }
    }
    public void StepOnce()
    {
        if (phase == Phase.Finished) return;
        int wb, bb;
        int changes = board.Step(out wb, out bb);
        generation++;
        string key = ComputeStateKey();
        if (seenStates != null && seenStates.Contains(key))
        {
            Finish();
            return;
        }
        if (seenStates != null) seenStates.Add(key);
        if (pvpToggle && pvpToggle.isOn) { whiteScore += wb; blueScore += bb; }
        if (changes == 0)
        {
            Finish();
            return;
        }
        UpdateUI();
    }

    void RandomizeBoard()
    {
        float dens = densitySlider ? densitySlider.value : 0.2f;
        if (pvpToggle && pvpToggle.isOn)
        {
            System.Func<Owner> pick = () => Random.value < 0.5f ? Owner.White : Owner.Blue;
            board.Randomize(dens, pick);
        }
        else board.Randomize(dens);
        generation = 0;
        whiteScore = blueScore = whitePlaced = bluePlaced = 0;
        seenStates = null;
        UpdateUI();
    }
    void ClearBoard()
    {
        Pause();
        board.ClearAll();
        generation = 0; whiteScore = blueScore = whitePlaced = bluePlaced = 0;
        phase = (pvpToggle && pvpToggle.isOn) ? Phase.PvPPlacement : Phase.Setup;
        seenStates = null;
        UpdateUI();
    }
    void UpdateUI()
    {
        if (genLabel)    genLabel.text    = $"Gen: {generation}";
        if (scoreWhite)  scoreWhite.text  = $"White: {whiteScore}";
        if (scoreBlue)  scoreBlue.text  = $"Blue: {blueScore}";
        if (phaseLabel)  phaseLabel.text  = phase.ToString();
        if (playBtn)
        {
            var t = playBtn.GetComponentInChildren<TMP_Text>();
            if (t) t.text = phase == Phase.Running ? "Pause" : "Play";
            playBtn.interactable = (phase != Phase.Finished);
        }
        if (stepBtn)   stepBtn.interactable   = phase!=Phase.Running && phase!=Phase.Finished;
        if (randomBtn) randomBtn.interactable = phase!=Phase.Running;
        if (clearBtn)  clearBtn.interactable  = phase!=Phase.Running;
    }
    public bool ToggleAtWorld(Vector3 world, bool alive, bool erase)
    {
        if (!(phase==Phase.Setup || phase==Phase.PvPPlacement || phase==Phase.Paused)) return false;
        if (!board.WorldToIndex(world, out int x, out int y)) return false;
        var cell = board.cells[x,y];
        if (erase)
        {
            if (cell.Alive) cell.SetForSetup(false, Owner.None);
            return true;
        }
        var ownerNow = (phase==Phase.PvPPlacement) ? activeOwner : Owner.White;
        bool wasDead = !cell.Alive;
        cell.SetForSetup(alive, ownerNow);
        if (phase==Phase.PvPPlacement && alive && wasDead)
        {
            AdvancePlacementCount(1);
            activeOwner = (activeOwner==Owner.White) ? Owner.Blue : Owner.White;
            UpdateUI();
        }
        return true;
    }
    void AdvancePlacementCount(int added)
    {
        if (activeOwner==Owner.White) whitePlaced += added; else bluePlaced += added;
        if (whitePlaced>=seedsPerPlayer && bluePlaced>=seedsPerPlayer)
            phase = Phase.Paused;
        else if (activeOwner==Owner.White && whitePlaced>=seedsPerPlayer)
            activeOwner = Owner.Blue;
        else if (activeOwner==Owner.Blue && bluePlaced>=seedsPerPlayer)
            activeOwner = Owner.White;
        UpdateUI();
    }
    void Finish()
    {
        if (loop!=null) StopCoroutine(loop);
        loop = null;
        phase = Phase.Finished;
        UpdateUI();
    }
    string ComputeStateKey()
    {
        var sb = new StringBuilder(board.width * board.height + 8);
        sb.Append(board.width).Append('x').Append(board.height).Append('|');
        for (int y = 0; y < board.height; y++)
            for (int x = 0; x < board.width; x++)
            {
                var c = board.cells[x,y];
                char ch = '0';
                if (c.Alive) ch = (c.Owner == Owner.White) ? '1' : '2';
                sb.Append(ch);
            }
        return sb.ToString();
    }
}