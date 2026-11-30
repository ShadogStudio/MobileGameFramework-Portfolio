using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
namespace MobileGameFramework.UI {
 [RequireComponent(typeof(GameStageBridge))]
 public sealed class Match3Game:MonoBehaviour {
  public Match3StageCatalog stageCatalog;
  Match3StageSettings settings;int? activePointer;
  Match3RoundPanel roundPanel;bool awaitingStart;
  public TMP_FontAsset font; public TMP_Text textTemplate;
  Match3Board board;GameStageBridge bridge;RectTransform safe,grid;GridLayoutGroup layout;
  readonly Button[] tiles=new Button[64];readonly Match3Gem[] gems=new Match3Gem[64];
  TMP_Text title,stats,message;Button retry,exit;int selected=-1,moves,score,target,stage;bool busy,ended,practice,won,saved;
  readonly Color[] palette={new Color32(255,116,144,255),new Color32(87,218,190,255),new Color32(255,208,99,255),new Color32(164,142,255,255),new Color32(100,190,255,255),new Color32(255,154,83,255)};
  void Awake(){
   Build();bridge=GetComponent<GameStageBridge>();bridge.ready.AddListener(Ready);
   bridge.cleared.AddListener(()=>{saved=true;message.text="목표 달성! 진행도를 저장했어요.";ShowOutcome();});
   bridge.failed.AddListener(reason=>{
    if(practice&&!bridge.IsReady)return;
    message.text=reason;
    if(ended&&won)ShowOutcome(reason);
    else if(roundPanel.Visible)roundPanel.Status.text=reason;
   });
  }
  IEnumerator Start(){yield return new WaitForSeconds(.5f);if(!bridge.IsReady)Begin(true);}
  void Ready(){Begin(false);}
  public void Preview(){Build();Begin(true);}
  void Begin(bool demo){
   practice=demo;stage=demo?1:bridge.Progress.stage;awaitingStart=false;roundPanel.Hide();selected=-1;activePointer=null;busy=ended=won=saved=false;
   retry.gameObject.SetActive(false);
   try{if(stageCatalog==null)throw new InvalidOperationException("3매치 스테이지 설정을 연결해 주세요.");settings=stageCatalog.GetStage(stage);}
   catch(Exception e){board=null;ended=true;message.text=e.Message;title.text="스테이지 설정 확인 필요";stats.text="로비로 돌아가 설정을 확인해 주세요.";foreach(var tile in tiles)tile.interactable=false;return;}
   target=settings.targetScore;moves=settings.moves;score=0;
   board=new Match3Board(settings.seed<0?Environment.TickCount:settings.seed,settings.colors);
   message.text="조각을 밀거나 이웃한 두 칸을 눌러 바꿔 보세요.";awaitingStart=true;Draw();ShowIntro();
  }
  public bool TryBeginPointer(int id){if(board==null||busy||ended||awaitingStart||activePointer.HasValue)return false;activePointer=id;return true;}
  public void EndPointer(int id){if(activePointer==id)activePointer=null;}
  public void Swipe(int cell,int dx,int dy){
   if(board==null||busy||ended||awaitingStart||cell<0||cell>=64||Math.Abs(dx)+Math.Abs(dy)!=1)return;
   int x=cell%8+dx,y=cell/8+dy;selected=-1;
   if(x<0||x>=8||y<0||y>=8){Draw();return;}
   StartCoroutine(Exchange(cell,y*8+x));
  }
  public void Select(int i){
   if(board==null||busy||ended||awaitingStart)return;
   if(selected<0){selected=i;Draw();return;}if(selected==i){selected=-1;Draw();return;}
   if(!Match3Board.Adjacent(selected,i)){selected=i;Draw();return;}
   int a=selected;selected=-1;StartCoroutine(Exchange(a,i));
  }
  IEnumerator Exchange(int a,int b){
   busy=true;Draw();bool valid=board.TrySwap(a,b);
   yield return Match3Motion.Exchange(gems[a],gems[b],!valid);
   Draw();
   if(!valid){busy=false;message.text="3개 이상 이어지는 교환만 가능해요.";Draw();yield break;}
   moves--;yield return Resolve();
  }
  IEnumerator Resolve(){
   int combo=0;Draw();
   for(int wave=0;wave<100;wave++){
    var matches=board.Matches();if(matches.Count==0)break;combo++;score+=matches.Count*10*Math.Min(combo,5);
    message.text=combo>1?"연쇄 "+combo+"!":"좋아요!";
    yield return Match3Motion.Remove(gems,matches);
    int[] distances=board.Collapse(matches);Draw();
    yield return Match3Motion.Fall(gems,distances,layout.cellSize.y+layout.spacing.y);
   }
   if(board.Matches().Count>0||!board.HasMove()){board.Regenerate();message.text="새로운 조합으로 보드를 섞었어요.";}
   busy=false;
   if(score>=target){ended=won=true;ShowOutcome();if(!practice)bridge.CompleteStage();}
   else if(moves==0){ended=true;ShowOutcome();}
   Draw();
  }
  void ShowIntro(){
   roundPanel.Show(practice?"연습 모드":"스테이지 "+stage,"이번 스테이지 목표",target.ToString("N0")+"점 달성",
    "이동 "+moves+"회 안에 목표를 달성하세요.\n같은 조각을 가로 또는 세로로 3개 이상!\n조각을 밀거나 이웃한 두 칸을 눌러 보세요.",
    practice?"연습 모드 · 하트와 진행도를 저장하지 않아요.":"입장할 때 사용한 하트는\n로비로 돌아가도 반환되지 않아요.",
    new Color32(87,218,190,255),"시작하기",StartRound,"로비로 돌아가기",Exit);
  }
  void StartRound(){if(!awaitingStart||board==null)return;awaitingStart=false;roundPanel.Hide();Draw();}
  void ShowOutcome(string error=null){
   if(!ended)return;
   string metric=score.ToString("N0")+" / "+target.ToString("N0")+"점";
   string detail="사용한 이동 "+(settings.moves-moves)+"회  ·  남은 이동 "+moves+"회";
   string caption=practice?"연습 모드":"스테이지 "+stage;
   if(won){
    string status=practice?"연습 완료 · 진행도는 저장하지 않아요.":saved?
     (stage<stageCatalog.stages.Length?"진행도 저장 완료\n로비에서 다음 스테이지를 시작하세요.":"진행도 저장 완료\n준비된 스테이지를 모두 마쳤어요."):
     (error??"클리어 진행도를 저장하고 있어요.");
    roundPanel.Show(caption,"목표 달성!",metric,detail,status,new Color32(87,218,190,255),
     practice?"다시 연습":saved?"로비로 돌아가기":error!=null?"저장 다시 시도":"저장 중…",
     practice?(Action)Retry:saved?(Action)Exit:error!=null?(Action)Retry:null,
     practice?"로비로 돌아가기":null,practice?(Action)Exit:null);
   }else{
    detail="목표까지 "+Math.Max(0,target-score).ToString("N0")+"점 남았어요.\n"+detail;
    roundPanel.Show(caption,"다음에는 할 수 있어요!",metric,detail,error??
     (practice?"다른 조합으로 다시 연습해 보세요.":"재도전하면 시작 하트가 사용됩니다."),new Color32(255,208,99,255),
     practice?"다시 연습":"재도전",Retry,"로비로 돌아가기",Exit);
   }
  }
  void Retry(){
   if(busy||awaitingStart||!ended)return;
   if(won&&!practice){if(!saved)bridge.CompleteStage();return;}
   if(!practice){
    string blocked=StageSession.Instance.Progress.CheckStart();if(blocked!=null){ShowOutcome(blocked);return;}
    try{StageSession.Instance.Progress.ConsumeStart();}
    catch{ShowOutcome("재도전을 시작하지 못했어요. 하트 또는 저장 상태를 확인해 주세요.");return;}
   }
   Begin(practice);
  }
  void Exit(){
   if(busy||(won&&!practice&&!saved))return;
   if(practice)SceneManager.LoadScene("Lobby");else bridge.ReturnToLobby();
  }
  void Draw(){if(board==null)return;title.text="PRISM MATCH  ·  "+(practice?"연습":"STAGE "+stage);stats.text="점수  "+score+" / "+target+"          남은 이동  "+moves;
   for(int i=0;i<64;i++){gems[i].SetKind(board[i],palette[board[i]]);gems[i].transform.localScale=Vector3.one;gems[i].rectTransform.anchoredPosition=Vector2.zero;tiles[i].image.color=i==selected?new Color32(100,112,155,255):new Color32(35,45,73,255);tiles[i].interactable=!busy&&!ended&&!awaitingStart;}
   exit.interactable=!busy&&!(won&&!practice&&!saved);exit.gameObject.SetActive(!awaitingStart&&!ended);
  }
  void Update(){if(safe==null)return;var area=Screen.safeArea;if(Screen.width>0&&Screen.height>0){safe.anchorMin=area.min/new Vector2(Screen.width,Screen.height);safe.anchorMax=area.max/new Vector2(Screen.width,Screen.height);}Arrange();}
  public void Arrange(){if(safe==null)return;roundPanel?.Arrange(safe.rect.size);if(busy)return;float side=Mathf.Max(128,Mathf.Min(safe.rect.width*.90f,safe.rect.height*.59f));grid.sizeDelta=new Vector2(side,side);layout.cellSize=Vector2.one*((side-7*8)/8);foreach(var t in new[]{title,stats,message})t.rectTransform.sizeDelta=new Vector2(safe.rect.width*.90f,90);if(retry!=null){((RectTransform)retry.transform).sizeDelta=new Vector2(safe.rect.width*.36f,80);((RectTransform)exit.transform).sizeDelta=new Vector2(safe.rect.width*.36f,80);}}
  RectTransform Rect(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
  void Anchor(RectTransform r,Vector2 at,Vector2 size){r.anchorMin=r.anchorMax=at;r.pivot=new Vector2(.5f,.5f);r.sizeDelta=size;}
  TMP_Text Text(string name,Transform parent,string value,int size,Vector2 anchor){
   TMP_Text t;
   if(textTemplate!=null)t=Instantiate(textTemplate,parent);
   else {var holder=Rect(name,parent);t=holder.gameObject.AddComponent<TextMeshProUGUI>();}
   var r=t.rectTransform;r.name=name;Anchor(r,anchor,new Vector2(900,90));t.font=font;t.text=value;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color32(234,239,255,255);t.raycastTarget=false;t.enableAutoSizing=true;t.fontSizeMin=18;t.fontSizeMax=size;t.gameObject.SetActive(true);return t;
  }
  Button Button(string name,Transform parent,string label,Vector2 anchor){var r=Rect(name,parent);Anchor(r,anchor,new Vector2(350,80));var image=r.gameObject.AddComponent<Image>();image.color=new Color32(57,72,111,255);var b=r.gameObject.AddComponent<Button>();var t=Text("Label",r,label,28,new Vector2(.5f,.5f));t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.sizeDelta=Vector2.zero;return b;}
  public void Build(){
   if(safe!=null)return;
   var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;gameObject.AddComponent<GraphicRaycaster>();
   var bg=Rect("Background",transform);bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.sizeDelta=Vector2.zero;bg.gameObject.AddComponent<Image>().color=new Color32(15,22,41,255);
   safe=Rect("SafeArea",transform);safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.sizeDelta=Vector2.zero;
   title=Text("Title",safe,"PRISM MATCH",42,new Vector2(.5f,.94f));stats=Text("Score",safe,"로비 연결 중",32,new Vector2(.5f,.86f));message=Text("Message",safe,"",28,new Vector2(.5f,.15f));
   grid=Rect("Board",safe);grid.gameObject.AddComponent<RectMask2D>();Anchor(grid,new Vector2(.5f,.51f),new Vector2(800,800));layout=grid.gameObject.AddComponent<GridLayoutGroup>();layout.constraint=GridLayoutGroup.Constraint.FixedColumnCount;layout.constraintCount=8;layout.spacing=Vector2.one*8;
   for(int i=0;i<64;i++){int cell=i;tiles[i]=Button("Tile"+i,grid,"",Vector2.zero);tiles[i].GetComponentInChildren<TMP_Text>().gameObject.SetActive(false);tiles[i].onClick.AddListener(()=>Select(cell));var input=tiles[i].gameObject.AddComponent<Match3TileInput>();input.game=this;input.cell=i;var gem=Rect("Gem",tiles[i].transform);gem.anchorMin=Vector2.zero;gem.anchorMax=Vector2.one;gem.sizeDelta=Vector2.zero;gems[i]=gem.gameObject.AddComponent<Match3Gem>();gems[i].raycastTarget=false;}
   retry=Button("Retry",safe,"다시 연습",new Vector2(.3f,.065f));retry.onClick.AddListener(Retry);exit=Button("Exit",safe,"로비로",new Vector2(.7f,.065f));exit.onClick.AddListener(Exit);retry.gameObject.SetActive(false);roundPanel=new Match3RoundPanel(safe,font,textTemplate);Arrange();
  }
 }
}
