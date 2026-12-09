using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ToyKingdom
{
    /// <summary>Savaş arayüzü: süre, kapı canı, bölük kartları, komuta puanı, ipucu ve sonuç paneli.</summary>
    public class BattleHUD : MonoBehaviour
    {
        BattleManager bm;
        TMP_Text timerText;
        Image gateFill;
        TMP_Text gateText;
        TMP_Text commandText;
        Button buyCmd;
        TMP_Text buyCmdText;
        Image commandFill;
        TMP_Text hintText;
        float hintTimer;
        GameObject resultPanel;
        TMP_Text resultTitle;
        TMP_Text resultDetail;
        Image resultHeader;
        readonly List<UnitCardUI> cards = new List<UnitCardUI>();
        // bölük emirleri
        GameObject orderBar;
        TMP_Text orderTitle, haltLabel;
        SpriteRenderer selRing;

        void Start()
        {
            bm = BattleManager.Instance;
            if (bm == null || bm.Castle == null) { enabled = false; return; }
            Build();
            bm.SelectedUnitChanged += OnSelected;
            bm.BattleEnded += ShowResult;
            bm.Hint += ShowHint;
            bm.SquadSelected += OnSquadSelected;

            UnitData first = null;
            foreach (var c in cards)
                if (first == null && SaveSystem.Data.GetArmyCount(c.Data.unitId) > 0) first = c.Data;
            if (first != null) bm.SelectUnit(first);
            int cannons = Siege.CannonCount(bm.Castle), mines = Siege.MineCount(bm.Castle);
            if (cannons > 0 || mines > 0)
                ShowHint("Dikkat: kulelerde " + cannons + " top var, kale önünde gizli mayınlar olabilir. Bölüklerini dağınık gönder!", 7f);
            else ShowHint("Bir bölük seç, işaretli bölgeden rota çiz. Yoldaki bölüğe dokunarak emir ver", 6f);
        }

        void OnDestroy()
        {
            if (retreatAsk != null) Time.timeScale = timeBeforeAsk;
            if (bm == null) return;
            bm.SelectedUnitChanged -= OnSelected;
            bm.BattleEnded -= ShowResult;
            bm.Hint -= ShowHint;
            bm.SquadSelected -= OnSquadSelected;
        }

        void Build()
        {
            var canvas = UIFactory.Canvas("BattleUI", 10);
            var t = canvas.transform;

            // üst orta: kale adı ve kapı canı
            var top = UIFactory.Chip(t, "Top", new Vector2(620f, 108f), 26f);
            UIFactory.Place(top.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(620f, 108f));
            var name = UIFactory.Text(top.transform, "Name", bm.Castle.displayName, 32f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(580f, 46f));
            gateFill = UIFactory.Bar(top.transform, "GateBar", UIFactory.Red, new Vector2(0f, 16f), new Vector2(560f, 34f), new Vector2(0.5f, 0f));
            gateText = UIFactory.Text(gateFill.transform.parent, "Label", "Kapı", 24f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(gateText.rectTransform);
            if (UIFactory.LabelShadow != null) gateText.fontSharedMaterial = UIFactory.LabelShadow;

            // sağ üst: süre
            var timerBox = UIFactory.Chip(t, "Timer", new Vector2(170f, 84f));
            UIFactory.Place(timerBox.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -16f), new Vector2(170f, 84f));
            timerText = UIFactory.Text(timerBox.transform, "Value", "2:30", 44f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(timerText.rectTransform);

            // sol üst: geri çekil
            var retreat = UIFactory.Button(t, "Retreat", "Geri çekil", UIFactory.Hex("8C8577"), 28f);
            UIFactory.Place((RectTransform)retreat.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(220f, 80f));
            retreat.onClick.AddListener(() => AskRetreat(t));

            // alt: kartlar
            var row = UIFactory.Rect("Cards", t);
            UIFactory.Place(row, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 10f), new Vector2(900f, 180f));
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.LowerLeft;
            hlg.childControlWidth = hlg.childControlHeight = false;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;
            var db = UnitDatabase.Instance;
            if (db != null)
                foreach (var u in db.units)
                    if (u != null) cards.Add(UnitCardUI.Create(row, u));

            // sağ alt: komuta puanı
            var cmdBox = UIFactory.Chip(t, "Command", new Vector2(340f, 116f), 26f);
            UIFactory.Place(cmdBox.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 16f), new Vector2(340f, 116f));
            var cmdLabel = UIFactory.Text(cmdBox.transform, "Label", "Komuta puanı", 24f, new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Center, true);
            UIFactory.Place(cmdLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(320f, 36f));
            commandFill = UIFactory.Bar(cmdBox.transform, "Bar", UIFactory.Purple, new Vector2(0f, 16f), new Vector2(296f, 46f), new Vector2(0.5f, 0f));
            commandText = UIFactory.Text(commandFill.transform.parent, "Value", "0/10", 28f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(commandText.rectTransform);
            if (UIFactory.LabelShadow != null) commandText.fontSharedMaterial = UIFactory.LabelShadow;

            // komuta puanının solunda: altınla komuta puanı (savaş sandığı)
            buyCmd = UIFactory.Button(t, "BuyCommand", "", UIFactory.Gold, 24f);
            UIFactory.Place((RectTransform)buyCmd.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-376f, 16f), new Vector2(210f, 116f));
            buyCmdText = buyCmd.GetComponentInChildren<TMP_Text>();
            buyCmd.onClick.AddListener(() =>
            {
                if (bm.BuyCommand(out string why)) ShowHint("+" + BattleManager.CommandBuyAmount + " komuta puanı", 1.5f);
                else if (why != null) ShowHint(why, 1.5f);
            });

            // seçili bölüğe emirler (sağ altta, komuta puanının üstünde)
            var bar = UIFactory.Chip(t, "Orders", new Vector2(700f, 116f), 26f);
            UIFactory.Place(bar.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 150f), new Vector2(700f, 116f));
            orderTitle = UIFactory.Text(bar.transform, "Title", "", 22f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Left, true);
            UIFactory.Place(orderTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -4f), new Vector2(660f, 30f));
            var halt = UIFactory.Button(bar.transform, "Halt", "Dur", UIFactory.Hex("4A5568"), 28f);
            UIFactory.Place((RectTransform)halt.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 10f), new Vector2(210f, 72f));
            haltLabel = halt.GetComponentInChildren<TMP_Text>();
            halt.onClick.AddListener(() => { var q = bm.SelectedSquad; if (q == null) return; q.SetHalt(!q.Halted); ShowHint(q.Halted ? "Bölük olduğu yeri tutuyor" : "Bölük ilerliyor", 2f); RefreshOrders(); });
            var withdraw = UIFactory.Button(bar.transform, "Withdraw", "Geri çekil", UIFactory.Hex("8C8577"), 26f);
            UIFactory.Place((RectTransform)withdraw.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(244f, 10f), new Vector2(210f, 72f));
            withdraw.onClick.AddListener(() => { var q = bm.SelectedSquad; if (q == null) return; q.Withdraw(); ShowHint("Bölük toplanma alanına çekiliyor", 2f); bm.SelectSquad(null); });
            var charge = UIFactory.Button(bar.transform, "Charge", "Hücum!", UIFactory.Red, 30f);
            UIFactory.Place((RectTransform)charge.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(472f, 10f), new Vector2(212f, 72f));
            charge.onClick.AddListener(() => { var q = bm.SelectedSquad; if (q == null) return; q.Charge(); Sfx.Play("sfx_deploy", 0.9f, 0.05f, 0.2f, 0.8f); ShowHint("Hücum! Bölük doğrudan hedefe koşuyor", 2f); RefreshOrders(); });
            orderBar = bar.gameObject;
            orderBar.SetActive(false);

            // ipucu
            hintText = UIFactory.Text(t, "Hint", "", 32f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Place(hintText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1300f, 60f));
            hintText.outlineWidth = 0.25f;
            hintText.outlineColor = new Color32(40, 20, 0, 255);

            // sonuç paneli
            var dim = UIFactory.Panel(t, "Result", UIFactory.Dim);
            UIFactory.Stretch(dim.rectTransform);
            var box = UIFactory.Window(dim.transform, "Box", new Vector2(820f, 540f), "", UIFactory.Blue, out resultTitle);
            UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 540f));
            resultHeader = box.transform.Find("Border/Header").GetComponent<Image>();
            resultTitle.alignment = TextAlignmentOptions.Center;
            UIFactory.Stretch(resultTitle.rectTransform, 30f, 0f, 30f, 0f);
            resultDetail = UIFactory.Text(box.transform, "Detail", "", 34f, UIFactory.BrownDark, TextAlignmentOptions.Center);
            UIFactory.Place(resultDetail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(740f, 200f));
            var back = UIFactory.Button(box.transform, "Back", "Haritaya dön", UIFactory.Blue, 36f);
            UIFactory.Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(400f, 100f));
            back.onClick.AddListener(bm.ReturnToMap);
            resultPanel = dim.gameObject;
            resultPanel.SetActive(false);
        }

        void OnSquadSelected(Squad q)
        {
            if (orderBar == null) return;
            orderBar.SetActive(q != null);
            RefreshOrders();
        }

        void RefreshOrders()
        {
            var q = bm.SelectedSquad;
            if (q == null) return;
            orderTitle.text = (Veterancy.Rank(q.Xp) > 0 ? Veterancy.Name(q.Xp) + " " : "") + q.Data.displayName + " bölüğü  ·  " + q.Alive + "/" + q.StartSize + " asker  ·  moral " + Mathf.RoundToInt(q.Morale);
            haltLabel.text = q.Halted ? "Devam" : "Dur";
        }

        /// <summary>Seçili bölüğün altında halka.</summary>
        void UpdateRing()
        {
            var q = bm.SelectedSquad;
            if (q != null && (!q.CanCommand || bm.State != BattleState.Playing)) { bm.SelectSquad(null); q = null; }
            if (q == null) { if (selRing != null) selRing.gameObject.SetActive(false); return; }
            if (selRing == null)
            {
                var art = GameArt.Instance;
                if (art == null || art.circle == null) return;
                selRing = new GameObject("SelectRing").AddComponent<SpriteRenderer>();
                selRing.sprite = art.circle;
                selRing.sortingOrder = -14990;
            }
            selRing.gameObject.SetActive(true);
            selRing.transform.position = q.Center() + Vector3.down * 0.05f;
            float p = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
            selRing.transform.localScale = new Vector3(1.8f, 1.05f, 1f) * p;
            selRing.color = new Color(1f, 0.85f, 0.3f, 0.35f);
            if (Time.frameCount % 15 == 0) RefreshOrders();
        }

        void OnSelected(UnitData u)
        {
            foreach (var c in cards) c.SetSelected(c.Data == u);
        }

        public void ShowHint(string msg) => ShowHint(msg, 3f);

        public void ShowHint(string msg, float seconds)
        {
            if (hintText == null) return;
            hintText.text = msg;
            hintTimer = seconds;
        }

        void Update()
        {
            if (bm == null) return;
            UpdateRing();
            UpdateCoach();
            if (bm.Command != null)
            {
                commandText.text = Mathf.FloorToInt(bm.Command.Current) + "/" + bm.Command.Max;
                UIFactory.SetBar(commandFill, bm.Command.Current / bm.Command.Max);
                if (buyCmd != null)
                {
                    int cost = bm.CommandBuyCost;
                    buyCmdText.text = "+" + BattleManager.CommandBuyAmount + " komuta\n<size=80%>" + cost + " altın</size>";
                    buyCmd.interactable = bm.State == BattleState.Playing && SaveSystem.Data.gold >= cost && bm.Command.Current < bm.Command.Max - 0.5f;
                }
            }
            int s = Mathf.CeilToInt(bm.TimeLeft);
            timerText.text = (s / 60) + ":" + (s % 60).ToString("00");
            timerText.color = s <= 20 ? UIFactory.Hex("FF6B5E") : Color.white;

            if (bm.Capturing)
            {
                UIFactory.SetBar(gateFill, bm.CaptureProgress);
                gateFill.color = UIFactory.Blue;
                gateText.text = "Kapıyı tut  %" + Mathf.RoundToInt(bm.CaptureProgress * 100f);
            }
            else
            {
                float hp = 1f;
                foreach (var g in bm.Field.Gates) if (g != null) hp = Mathf.Min(hp, g.Normalized);
                UIFactory.SetBar(gateFill, hp);
                gateText.text = bm.Field.Gates.Count > 1 ? "Kapılar" : "Kapı";
            }

            if (hintTimer > 0f)
            {
                hintTimer -= Time.deltaTime;
                if (hintTimer <= 0f) hintText.text = "";
            }
        }

        void ShowResult(BattleResult r)
        {
            hintText.text = "";
            resultPanel.SetActive(true);
            if (resultHeader != null)
            {
                resultHeader.color = r.victory ? UIFactory.Green : UIFactory.Red;
                var flat = resultHeader.transform.Find("Flat");
                if (flat != null) flat.GetComponent<Image>().color = UIFactory.Darken(resultHeader.color, 0.88f);
            }
            if (r.victory)
            {
                resultTitle.text = r.cityName + " fethedildi!";
                resultDetail.text = "Yıldız: " + r.stars + "/3\n+" + r.goldEarned + " altın" +
                                    (r.squadsLost > 0 ? "\nKaybedilen bölük: " + r.squadsLost : "") +
                                    (r.squadsPromoted > 0 ? "\n<color=#B86E00>Rütbesi yükselen bölük: " + r.squadsPromoted + "</color>" : "");
            }
            else
            {
                resultTitle.text = "Saldırı başarısız";
                resultDetail.text = "Ordunu güçlendirip tekrar dene.\nYarısı hayatta kalan bölükler tecrübe kazanarak döndü." +
                                    (r.squadsPromoted > 0 ? "\n<color=#B86E00>Rütbesi yükselen bölük: " + r.squadsPromoted + "</color>" : "");
            }
        }
    
        Coach coach;
        float firstDeployAt = -1f;
        bool ordersTaught;
        float orderSelectedAt = -1f;

        /// <summary>İlk fetihte savaşın nasıl oynandığını adım adım gösterir.</summary>
        void UpdateCoach()
        {
            var d = SaveSystem.Data;
            bool firstWar = d.tutorialStep == 0 && d.conqueredCities.Count == 0 && !SettingsPanel.Get(SettingsPanel.QuestKey, false);
            if (!firstWar || bm.State != BattleState.Playing || retreatAsk != null) { if (coach != null) coach.Hide(); return; }
            if (coach == null) coach = Coach.Create("BattleCoach");

            var gate = bm.Field != null && bm.Field.Gates.Count > 0 ? bm.Field.Gates[0] : null;
            if (bm.PlayerSquads.Count == 0 && firstDeployAt < 0f)
            {
                if (bm.SelectedUnit == null)
                {
                    var card = cards.Count > 0 ? (RectTransform)cards[0].transform : null;
                    if (card != null) coach.PointRect(card, "Bir bölük kartına dokun");
                    return;
                }
                if (gate == null) { coach.Hide(); return; }
                Vector3 g = gate.transform.position;
                // batı şeridinde, kapıya giden yolun üstünde bir başlangıç (güney şeridi kartların altında kalıyor)
                var f = bm.Field;
                float sx = f.Playable.xMin + BattleField.DeployBand * 0.7f;
                Vector3 start = f.Constrain(new Vector3(sx, Mathf.Clamp(g.y - 0.6f, f.Playable.yMin + BattleField.DeployBand + 0.5f, f.Playable.yMax - BattleField.DeployBand - 0.5f), 0f));
                coach.PointPath(start, Vector3.Lerp(start, g, 0.85f), "Parlak alandan başlayıp parmağınla kapıya doğru rota çiz");
                return;
            }
            if (firstDeployAt < 0f) firstDeployAt = Time.time;
            float since = Time.time - firstDeployAt;
            // sonra emirler: yoldaki bölüğe dokun, Dur / Geri çekil / Hücum!
            if (!ordersTaught && since > 2.5f)
            {
                var sel = bm.SelectedSquad;
                if (sel != null && orderBar != null && orderBar.activeSelf)
                {
                    if (orderSelectedAt < 0f) orderSelectedAt = Time.time;
                    var ch = orderBar.transform.Find("Charge") as RectTransform;
                    if (ch != null) coach.PointRect(ch, "Hücum! koşturur, Dur yerinde tutar, Geri çekil bölüğü kurtarır");
                    if (Time.time - orderSelectedAt > 6f) ordersTaught = true;
                    return;
                }
                Squad first = null;
                foreach (var q in bm.PlayerSquads) if (q != null && q.Members.Count > 0 && q.CanCommand) { first = q; break; }
                if (first != null && since < 25f)
                {
                    coach.PointWorld(first.Center(), "Yoldaki bölüğüne dokun: ona emir verebilirsin");
                    return;
                }
                ordersTaught = true;
            }
            if (since < 2.5f && gate != null)
                coach.PointWorld(gate.transform.position, "Bölükler kapıyı kıracak. Komuta puanı doldukça yeni bölük gönder");
            else coach.Hide();
        }

        GameObject retreatAsk;
        float timeBeforeAsk = 1f;

        /// <summary>Yanlışlıkla dokunup savaşı bitirmemek için onay: savaş bu sırada durur.</summary>
        void AskRetreat(Transform t)
        {
            if (bm.State != BattleState.Playing || retreatAsk != null) return;
            timeBeforeAsk = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            var dim = UIFactory.Panel(t, "RetreatAsk", UIFactory.Dim);
            UIFactory.Stretch(dim.rectTransform);
            retreatAsk = dim.gameObject;
            var box = UIFactory.Frame(dim.transform, "Box", new Vector2(760f, 380f));
            UIFactory.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 380f));
            var title = UIFactory.Text(box.transform, "Title", "Savaştan çekilmek mi?", 40f, UIFactory.BrownDark, TextAlignmentOptions.Center, true);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(680f, 60f));
            var body = UIFactory.Text(box.transform, "Body", "Kale alınmaz. Sağ kalan bölükler orduna geri döner.", 26f, UIFactory.Brown, TextAlignmentOptions.Center);
            UIFactory.Place(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(660f, 90f));
            var stay = UIFactory.Button(box.transform, "Stay", "Savaşa devam", UIFactory.Blue, 28f);
            UIFactory.Place((RectTransform)stay.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 40f), new Vector2(300f, 90f));
            stay.onClick.AddListener(CloseRetreatAsk);
            var go = UIFactory.Button(box.transform, "Go", "Çekil", UIFactory.Red, 28f);
            UIFactory.Place((RectTransform)go.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 40f), new Vector2(300f, 90f));
            go.onClick.AddListener(() => { CloseRetreatAsk(); bm.Retreat(); });
        }

        void CloseRetreatAsk()
        {
            if (retreatAsk != null) Destroy(retreatAsk);
            retreatAsk = null;
            Time.timeScale = timeBeforeAsk;
        }
}
}
