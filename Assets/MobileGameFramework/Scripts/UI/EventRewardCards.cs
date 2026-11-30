using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    // Presentation only. Claim eligibility and persistence remain in GameEvents.
    public sealed class EventRewardCards : MonoBehaviour
    {
        static readonly Color Ink = new Color32(24, 32, 56, 255);
        static readonly Color Panel = new Color32(36, 47, 76, 255);
        static readonly Color Gold = new Color32(255, 210, 112, 255);
        static readonly Color Muted = new Color32(188, 201, 225, 255);
        static readonly Color Mint = new Color32(145, 228, 193, 255);
        readonly List<Image> cards = new List<Image>();
        readonly List<TMP_Text> badges = new List<TMP_Text>();
        readonly List<TMP_Text> values = new List<TMP_Text>();
        readonly List<Image> dayArt = new List<Image>();
        Image heroArt;
        TMP_Text template, subtitle, period, progress;
        Image fill;
        bool attendance;

        public void Initialize(PopupWindow window, LobbyEvent data)
        {
            template = window.message;
            var frame = (RectTransform)window.transform;
            frame.anchorMin = new Vector2(.06f,.08f); frame.anchorMax = new Vector2(.94f,.92f);
            frame.offsetMin = frame.offsetMax = Vector2.zero;
            Paint(window.GetComponent<Image>(), Ink);
            Paint(window.title.transform.parent.GetComponent<Image>(), Ink);
            StyleButton(window.close, Panel, Color.white);
            StyleButton(window.cancel, Panel, Color.white);
            StyleButton(window.confirm, Gold, Ink);
            var old = window.GetComponent<EventPopupRows>();
            if (old != null) {
                old.period.gameObject.SetActive(false); old.description.gameObject.SetActive(false);
                old.rewards.gameObject.SetActive(false); old.status.gameObject.SetActive(false);
            }
            attendance = data.dayRewards != null && data.dayRewards.Length == 7;
            var root = Box("RewardCards", window.content, Ink);
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20,20,20,20); layout.spacing=14;
            layout.childControlWidth=true; layout.childControlHeight=true;
            layout.childForceExpandWidth=true; layout.childForceExpandHeight=false;
            Text(root, attendance ? "DAILY REWARDS" : "SPECIAL REWARD", 22, Gold);
            heroArt = Artwork(root, "EventArtwork", 180);
            subtitle=Text(root, data.description, 28, Color.white);
            period=Text(root, data.period, 20, Muted);
            progress=Text(root, "", 24, Gold);
            var track=Box("ProgressTrack",root,Panel); Height(track,8);
            fill=Box("ProgressFill",track,Gold).GetComponent<Image>();
            Stretch(fill.rectTransform,Vector2.zero,Vector2.one);
            if(attendance) {
                for(int row=0;row<3;row++) {
                    var line=new GameObject("DayRow"+(row+1),typeof(RectTransform),typeof(HorizontalLayoutGroup));
                    line.transform.SetParent(root,false);
                    var h=line.GetComponent<HorizontalLayoutGroup>();h.spacing=12;h.childControlWidth=true;h.childControlHeight=true;h.childForceExpandWidth=true;h.childForceExpandHeight=false;
                    for(int day=row*3;day<System.Math.Min(7,row*3+3);day++) AddCard(line.transform,day==6?"DAY 7 · 마지막 선물":"DAY "+(day+1),data.dayRewards[day]);
                }
            } else AddCard(root,"이번 이벤트의 선물",data.rewards);
            Text(root,attendance?"하루 한 번, 원하는 날에 찾아오세요.\n하루를 쉬어도 모은 출석은 사라지지 않아요.":"조건을 달성하고 선물을 받아 가세요.",22,Muted);
            var buttonImage=window.confirm.targetGraphic as Image;
            if(buttonImage!=null)buttonImage.color=Gold;
            window.confirm.GetComponentInChildren<TMP_Text>().color=Ink;
        }
        void AddCard(Transform parent,string title,string reward)
        {
            var card=Box("RewardCard"+(cards.Count+1),parent,Panel);cards.Add(card.GetComponent<Image>());
            var v=card.gameObject.AddComponent<VerticalLayoutGroup>();v.padding=new RectOffset(14,14,16,16);v.spacing=12;
            v.childControlWidth=true;v.childControlHeight=true;v.childForceExpandWidth=true;v.childForceExpandHeight=false;
            var width=card.gameObject.AddComponent<LayoutElement>();width.flexibleWidth=1;width.minWidth=0;width.preferredWidth=0;
            Text(card,title,24,Gold);
            dayArt.Add(Artwork(card, "DayArtwork", 100));
            var value=Text(card,reward,28,Color.white); values.Add(value);
            value.gameObject.AddComponent<LayoutElement>().minHeight=70;
            badges.Add(Text(card,"준비된 선물",22,Muted));
        }
        public void Bind(LobbyEvent data,EventStatus state,bool connected)
        {
            subtitle.text=data.description;period.text=data.period;
            SetArtwork(heroArt, data.eventImage);
            period.gameObject.SetActive(data.showPeriod);subtitle.gameObject.SetActive(!string.IsNullOrEmpty(data.description));
            progress.text=attendance?"나의 출석  "+data.claimedDays+" / 7":state==EventStatus.Claimed?"선물 받기 완료":"당신을 위한 특별한 선물";
            fill.rectTransform.anchorMax=new Vector2(attendance?Mathf.Clamp01(data.claimedDays/7f):state==EventStatus.Claimed?1:0,1);
            for(int i=0;i<cards.Count;i++) {
                SetArtwork(dayArt[i], attendance && data.dayImages != null && i < data.dayImages.Length ? data.dayImages[i] : null);
                bool done=attendance?i<data.claimedDays:state==EventStatus.Claimed;
                bool ready=connected&&state==EventStatus.Claimable&&(!attendance||i==data.claimedDays);
                cards[i].color=ready?new Color32(77,62,40,255):done?new Color32(28,65,65,255):Panel;
                badges[i].color=ready?Gold:done?Mint:Muted;
                badges[i].text=done?"수령 완료":ready?"지금 받을 수 있어요":state==EventStatus.Ended?"이벤트 종료":state==EventStatus.Upcoming?"곧 만나요":!connected?"잠시 기다려 주세요":attendance&&i==data.claimedDays?"다음 출석에 만나요":"기다리는 선물";
                values[i].text=attendance&&data.dayRewards!=null?data.dayRewards[i]:data.rewards;
                values[i].gameObject.SetActive(data.showRewards);
            }
        }
        TMP_Text Text(Transform parent,string value,int size,Color color)
        {
            var t=Instantiate(template,parent);t.name="Label";t.gameObject.SetActive(true);t.text=value;t.fontSize=size;t.color=color;
            t.alignment=TextAlignmentOptions.TopLeft;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.Normal;t.overflowMode=TextOverflowModes.Overflow;t.raycastTarget=false;
            var le=t.GetComponent<LayoutElement>();if(le!=null)Destroy(le);
            return t;
        }
        static RectTransform Box(string name,Transform parent,Color color)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);
            var image=g.GetComponent<Image>();image.color=color;image.raycastTarget=false;return (RectTransform)g.transform;
        }
        static void Height(RectTransform rect,float h){var l=rect.gameObject.AddComponent<LayoutElement>();l.minHeight=h;l.preferredHeight=h;}
        static Image Artwork(Transform parent,string name,float height) {
            var rect=Box(name,parent,Color.white);Height(rect,height);
            var art=rect.GetComponent<Image>();art.preserveAspect=true;rect.gameObject.SetActive(false);return art;
        }
        static void SetArtwork(Image art,Sprite sprite) {
            art.sprite=sprite;art.gameObject.SetActive(sprite!=null);
        }
        static void Paint(Image image,Color color){if(image==null)return;image.sprite=null;image.color=color;}
        static void StyleButton(Button button,Color color,Color text){
            Paint(button.targetGraphic as Image,color);
            var colors=button.colors;colors.normalColor=Color.white;colors.selectedColor=Color.white;colors.highlightedColor=new Color(.95f,.95f,.95f);colors.pressedColor=new Color(.8f,.8f,.8f);button.colors=colors;
            var label=button.GetComponentInChildren<TMP_Text>();if(label!=null)label.color=text;
        }
        static void Stretch(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    }
}
