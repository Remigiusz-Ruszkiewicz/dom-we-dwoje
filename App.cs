using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Styling;
using System.Globalization;
using static Dom.Kind;

namespace Dom;

public class App : Application
{
    public static Action<Action<string,string,string>> Connect = null!;
    public static Func<string,string,Task<string>> Write = null!;
    public static string Actor="1";
    public static bool Dark;
    public static Action<bool> ChangeTheme=_=>{};
    public static Action<Action> ConnectSpace=_=>{};
    public static Action Exit = ()=>{};
    public override void Initialize(){
        Styles.Add(new FluentTheme());
        RequestedThemeVariant=Dark?ThemeVariant.Dark:ThemeVariant.Light;
    }
    public override void OnFrameworkInitializationCompleted(){
        var view=new Home();
        if(ApplicationLifetime is ISingleViewApplicationLifetime web){
            // The browser host already accounts for all four iOS safe-area insets.
            TopLevel.SetAutoSafeAreaPadding(view,false);
            web.MainView=view;
        }
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow=new Window{Title="Home Planner • Podgląd lokalny",Width=406,Height=820,Content=view};
        base.OnFrameworkInitializationCompleted();
    }
}

public class Home : UserControl
{
    const string Ink="#182F32", Green="#126756", Mist="#E3F2EC", Muted="#50676A", Red="#AF3F2A", White="#FFFFFF", OnDark="#FFFFFFFF";
    static readonly CultureInfo Pl=new("pl-PL");
    static IBrush C(string hex)=>Brush.Parse(!App.Dark?hex:hex switch{
        Ink=>"#F1F8F6", Green=>"#79DDC0", Mist=>"#253D40", Muted=>"#B4C8CB", Red=>"#FF998A",
        White=>"#1B282D", "#F3F6F4"=>"#10191C", "#DFE8E3"=>"#304449", "#FFE8E1"=>"#442526", _=>hex});
    static string Person(string id)=>id switch{"1"=>"Remik","2"=>"Wiktoria",_=>"Razem"};
    static string Pct(decimal value,decimal total)=>total==0?"—":(value/total).ToString("P0",Pl);
    static ProgressBar Bar(decimal value,decimal total,string color=Green)=>new(){
        Value=total<=0?0:(double)Math.Clamp(value/total*100,0,100),Height=9,Foreground=C(color),Background=C(Mist)
    };
    static TextBox Input(string value="",string hint="")=>new(){Text=value,Watermark=hint,MaxLength=80,MinHeight=46,FontSize=16};
    static string Money(decimal n)=>n.ToString("N2",Pl)+" zł";
    static string Num(decimal n)=>n.ToString("0.###",Pl);
    static string Qty(Entry e)=>Num(e.Amount)+" "+e.Unit;
    static TextBlock T(string s,double size=15,string color=Ink,bool bold=false)=>new(){
        Text=s,FontSize=size,Foreground=C(color),FontWeight=bold?FontWeight.SemiBold:FontWeight.Normal,
        TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    static StackPanel Stack(params Control[] items){
        var p=new StackPanel{Spacing=8};
        foreach(var i in items)p.Children.Add(i);
        return p;
    }
    static Grid Row(Control a,Control b,string widths="*,Auto"){
        var g=new Grid{ColumnDefinitions=new(widths),ColumnSpacing=8};
        g.Children.Add(a);Grid.SetColumn(b,1);g.Children.Add(b);return g;
    }
    static Border Card(Control c,string bg=White)=>new(){Child=c,Padding=new(16),Background=C(bg),CornerRadius=new(19)};
    static Button B(string label,Action click,string bg=Mist,string fg=Green,double size=14){
        var b=new Button{Content=label,FontWeight=FontWeight.SemiBold,FontSize=size,Background=C(bg),Foreground=C(fg),
            HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Center,
            MinHeight=45,CornerRadius=new(13),Padding=new(10,8)};
        b.Click+=(_,_)=>click();return b;
    }
    static Button MainButton(string s,Action click)=>B(s,click,App.Dark?"#75DBBD":Green,App.Dark?"#102F2B":White);
    StackPanel body=null!;
    ScrollViewer scroll=null!;
    TextBlock status=null!;
    TextBlock note=null!;
    UniformGrid nav=null!;
    readonly string[] tabs=["Pulpit","Budżet","Zakupy","Kupione","Cele"];
    readonly string[] icons=["M3 21H21 M5 18V11H8V18Z M11 18V4H14V18Z M17 18V8H20V18Z","M3 6H21V20H3Z M3 6L17 2V6 M21 11H15V15H21","M2 3H5L8 16H19L22 7H6 M8 20H11 M17 20H20","M5 3H19V21L15 19L12 21L9 19L5 21Z M8 8H16 M8 12H14","M12 2A10 10 0 1 1 11.99 2 M12 7A5 5 0 1 1 11.99 7 M12 12L22 2"];
    House data=new();
    DateTime month=new(DateTime.Today.Year,DateTime.Today.Month,1);
    string M=>month.ToString("yyyy-MM",CultureInfo.InvariantCulture);
    string revision="",formRevision="",mode="";
    bool editing,busy,loaded;
    int tab;
    bool year;
    string Who(Entry e)=>e.Purchase!=null?Person(e.Purchase.Buyer):e.Person switch{"1"=>data.People[0],"2"=>data.People[1],_=>"Razem"};
    public Home(){
        BuildShell();
        App.ConnectSpace(()=>{
            if(TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox box && !box.IsReadOnly)
                box.SelectedText=" ";
        });
        App.Connect(Receive);
    }
    void BuildShell(){
        {
            body=new(){Spacing=12,Margin=new(16,8,16,24)};
            scroll=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxWidth=610};
            status=T(status?.Text??"Łączenie…",12,mode is "live" or "local"?Green:Red);
            note=T("",14,Red,true);
            nav=new(){Rows=1,Columns=5,HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new(0,5)};
        }
        Background=C("#F3F6F4");
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
        var root=new Grid{RowDefinitions=new("Auto,*,Auto")};
        var top=Stack(Row(Row(T("Home Planner",18,Green,true),status),B("Profil",Profile,White)),note);
        top.MaxWidth=578;
        note.IsVisible=false;
        note.PropertyChanged+=(_,e)=>{if(e.Property==TextBlock.TextProperty)note.IsVisible=!string.IsNullOrEmpty(note.Text);};
        top.Margin=new(16,10,16,0);
        root.Children.Add(top);scroll.Content=body;Grid.SetRow(scroll,1);root.Children.Add(scroll);
        var foot=new Border{Child=nav,Background=C(White),BorderBrush=C("#DFE8E3"),BorderThickness=new(0,1,0,0)};Grid.SetRow(foot,2);root.Children.Add(foot);Content=root;
    }
    void Receive(string json,string version,string state){
        mode=state;
        status.Text=state switch{"live"=>"● Na żywo","local"=>"● Tylko lokalnie","denied"=>"Brak dostępu",_=>"Offline • bez zapisu"};
        status.Foreground=C(state is "live" or "local"?Green:Red);
        if(version=="")return;
        if(loaded && revision==version)return;
        data=House.Decode(json);
        if(data.People.SequenceEqual(new[]{"Osoba 1","Osoba 2"}))data=data with {People=["Remik","Wiktoria"]};
        revision=version;loaded=true;
        if(!editing) Draw();
        else if(!busy) note.Text="Dane zmieniono na drugim urządzeniu. Wróć i otwórz wpis ponownie.";
    }
    void Go(int page){
        if(busy)return;
        tab=page;editing=false;note.Text="";scroll.Offset=default;Draw();
    }
    void Form(string title){
        editing=true;formRevision=revision;note.Text="";body.Children.Clear();scroll.Offset=default;
        Add(Row(T(title,24,Ink,true),B("Wróć",()=>Go(tab))));
    }
    void Add(Control control)=>body.Children.Add(control);
    void Heading(string label)=>Add(T(label,19,Ink,true));
    async void Save(Func<House,House> change,Action? after=null){
        if(busy)return;
        if(!loaded || mode is not ("live" or "local")){note.Text="Poczekaj na połączenie z bazą.";return;}
        if(editing && formRevision!=revision){note.Text="Dane się zmieniły. Wróć i ponów operację.";return;}
        try{
            var next=change(data);
            busy=true;body.IsEnabled=false;note.Text="Zapisywanie…";
            string result=await App.Write(revision,next.Encode());
            if(result!="ok"){note.Text=result;return;}
            busy=false;after?.Invoke();Go(tab);
        }catch(InvalidOperationException ex){note.Text=ex.Message;}
        catch{note.Text="Nie potwierdzono zapisu. Sprawdź połączenie i odśwież dane.";}
        finally{busy=false;body.IsEnabled=true;}
    }
    void Draw(){
        nav.Children.Clear();body.Children.Clear();
        for(int i=0;i<tabs.Length;i++){
            int n=i;var color=i==tab?Green:Muted;
            var button=B("",()=>Go(n),i==tab?Mist:White,color);
            var icon=new Avalonia.Controls.Shapes.Path{Data=Geometry.Parse(icons[i]),Stroke=C(color),StrokeThickness=1.8,Width=24,Height=24,HorizontalAlignment=HorizontalAlignment.Center};
            var label=T(tabs[i],11.5,color,true);label.HorizontalAlignment=HorizontalAlignment.Center;
            var content=Stack(icon,label);content.Spacing=3;button.Content=content;button.Padding=new(0,6);button.Margin=new(2,0);button.MinWidth=0;
            nav.Children.Add(button);
        }
        if(tab==0){
            Add(Row(B("Miesiąc",()=>{year=false;Go(0);},year?White:Mist),B("Cały rok",()=>{year=true;Go(0);},year?Mist:White),"*,*"));
        }
        if(tab<2 || tab==3 || tab==4){
            var annual=tab==0 && year;
            var title=T(annual?month.Year.ToString():Pl.TextInfo.ToTitleCase(month.ToString("MMMM yyyy",Pl)),18,Ink,true);title.HorizontalAlignment=HorizontalAlignment.Center;
            Add(Row(B(" ‹ ",()=>{month=month.AddMonths(annual?-12:-1);Go(tab);}),Row(title,B(" › ",()=>{month=month.AddMonths(annual?12:1);Go(tab);})),"Auto,*"));
        }
        switch(tab){
            case 0:if(!year)Overview();Stats();break;
            case 1:Budget();break;
            case 2:Products();break;
            case 3:History();break;
            case 4:Goals();break;
        }
    }
    void Overview(){
        var bills=data.Get(Bill,M).Where(i=>!i.Paid).OrderBy(i=>i.Day).ToList();
        var hero=Stack(T("Po rachunkach, wydatkach i oszczędnościach",13,"#C5E7D7"),
            T(Money(data.Available(M)),29,OnDark,true),
            T("Wpłaty   "+Money(data.Sum(Income,M)),15,OnDark),
            T("Do opłacenia   "+Money(bills.Sum(i=>i.Amount)),15,OnDark),
            BudgetBar(),
            B("+  Dodaj wydatek",()=>Edit(Expense),"#D5F5AD","#102F2B"));
        hero.Spacing=9;Add(Card(hero,"#124E46"));
        Add(Row(B("Wpłata",()=>Edit(Income)),B("Rachunek",()=>Edit(Bill)),"*,*"));
        Heading("Do zrobienia");
        Add(Card(Row(Stack(T("Lista zakupów",16,Ink,true),T($"Do kupienia • {data.Get(Buy).Count()}",14,Muted)),B("Otwórz",()=>Go(2)))));
        if(!bills.Any())Add(Card(T("Brak rachunków do opłacenia w tym miesiącu.",14,Muted)));
        foreach(var i in bills)Line(i);

    }
    void Budget(){
        decimal free=data.Sum(Income,M)-data.Sum(Jar,M)-data.Sum(Saving,M)-data.Items.Where(i=>i.Month==M && i.Parent=="" && i.Type is Bill or Expense).Sum(i=>i.Amount);
        Add(Card(Stack(T("Poza skarbonkami • po odjęciu limitów",13,Muted),T(Money(free),24,free<0?Red:Green,true),
            T("Po wszystkich zobowiązaniach zostaje "+Money(data.Available(M)),14),BudgetBar(false))));
        Add(Row(MainButton("+ Wpłata",()=>Edit(Income)),MainButton("+ Wydatek",()=>Edit(Expense)),"*,*"));
        Add(Row(B("+ Skarbonka",()=>Edit(Jar)),B("+ Rachunek",()=>Edit(Bill)),"*,*"));
        Add(B("Kopiuj plan z poprzedniego miesiąca",()=>Save(h=>h.CopyPlan(month.AddMonths(-1).ToString("yyyy-MM"),M)),White,Green,12));
        foreach(var (kind,title) in new[]{(Jar,"Skarbonki"),(Income,"Wpłaty"),(Bill,"Rachunki"),(Expense,"Wydatki"),(Saving,"Na cele")}){
            var list=data.Get(kind,M).OrderBy(i=>i.Day).ToList();
            if(list.Count==0)continue;
            Heading(title+" · "+Money(list.Sum(i=>i.Amount)));
            foreach(var e in list)if(kind==Jar)Meter(e);else Line(e);
        }
    }
    void Line(Entry e){
        if(e.Purchase!=null){ReceiptCard(e);return;}
        string parent=data.Items.Find(i=>i.Id==e.Parent)?.Name??"";
        var desc=Who(e)+(e.Type==Saving?" · "+e.Month:"")+(parent!=""?" · "+parent:"");
        if(e.Type==Bill){
            var due=month.AddDays(Math.Min(e.Day,DateTime.DaysInMonth(month.Year,month.Month))-1);
            desc+=(e.Paid?" · Opłacony":(due<DateTime.Today?" · Po terminie ":" · Do ")+due.ToString("dd.MM"));
        }
        var card=Stack(Row(T(e.Name,16,Ink,true),T(Money(e.Amount),15,Green,true)),Row(T(desc,14,Muted),B("Edytuj",()=>Edit(e.Type,e))));
        if(e.Type==Bill)card.Children.Add(B(e.Paid?"Cofnij opłacenie":"Oznacz jako opłacony",()=>Save(h=>h.Put(e with {Paid=!e.Paid}))));
        Add(Card(card));
    }
    void Meter(Entry e){
        decimal used=data.Used(e.Id);
        var left=e.Amount-used;var goal=e.Type==Goal;
        var card=Stack(Row(T(e.Name,18,Ink,true),B("Edytuj",()=>Edit(e.Type,e))),
            Row(T(Money(used)+" / "+Money(e.Amount)),T(Pct(used,e.Amount),14,Green,true)),Bar(used,e.Amount,left<0&&!goal?Red:Green),
            T(goal?(left<=0?"Cel osiągnięty!":"Brakuje "+Money(left)):"Zostało "+Money(left),14,left<0&&!goal?Red:Muted));
        if(goal)card.Children.Add(MainButton("+ Odłóż na cel",()=>Edit(Saving,null,e)));
        Add(Card(card));
    }
    void Goals(){
        Heading("Wspólne cele");Add(T("Wpłata na cel pomniejsza budżet wybranego miesiąca. Postęp obejmuje wszystkie miesiące.",14,Muted));
        Add(MainButton("+ Nowy cel",()=>Edit(Goal)));
        foreach(var e in data.Get(Goal)){
            Meter(e);
            foreach(var s in data.Get(Saving).Where(i=>i.Parent==e.Id))Line(s);
        }
    }
    Control BudgetBar(bool hero=true){
        var income=data.Sum(Income,M);
        var used=income-data.Available(M);
        return Stack(Row(T("Wykorzystanie budżetu",13,hero?"#C5E7D7":Muted),
            T(Pct(used,income),14,hero?"#D5F5AD":Green,true)),
            Bar(used,income,used>income?Red:hero?"#D5F5AD":Green));
    }
    void Stats(){
        var period=year?M[..4]:M;
        decimal total(Kind k)=>data.Total(k,period);
        var income=total(Income);
        var spent=data.Spent(period);
        var saved=total(Saving);
        var planned=total(Bill)+total(Expense)-spent;
        Heading(year?"Podsumowanie roku":"Podsumowanie miesiąca");
        Control metric(string label,decimal value)=>Row(T(label,14,Muted),T(Money(value),15,Ink,true));
        Add(Card(Stack(metric("Wpłaty",income),metric("Wydane",spent),metric("Na cele",saved),
            metric("Nieopłacone rachunki",planned),metric("Po zobowiązaniach",income-spent-saved))));
        var costs=data.Items.Where(i=>i.Month.StartsWith(period,StringComparison.Ordinal) && i.Amount>0 &&
            (i.Type==Expense || i.Type==Bill && i.Paid));
        var groups=costs.GroupBy(i=>string.IsNullOrWhiteSpace(i.Category)?
            data.Items.Find(j=>j.Id==i.Parent)?.Name??(i.Type==Bill?"Rachunki":"Pozostałe"):i.Category,StringComparer.CurrentCultureIgnoreCase)
            .Select(g=>(Name:g.Key,Total:g.Sum(i=>i.Amount))).OrderByDescending(g=>g.Total);
        var breakdown=Stack(T("Na co wydajemy",17,Ink,true));
        foreach(var g in groups){
            breakdown.Children.Add(metric(g.Name+" · "+Pct(g.Total,spent),g.Total));
            breakdown.Children.Add(Bar(g.Total,spent));
        }
        if(spent==0)breakdown.Children.Add(T("Po pierwszym wydatku pojawi się podział na kategorie.",14,Muted));
        Add(Card(breakdown));
        Settlement(period);
        if(year){
            var months=Enumerable.Range(1,12).Select(n=>new DateTime(month.Year,n,1)).ToList();
            var max=months.Max(d=>data.Spent(d.ToString("yyyy-MM")));
            var chart=Stack(T("Wydatki w kolejnych miesiącach",17,Ink,true));
            foreach(var d in months){
                var value=data.Spent(d.ToString("yyyy-MM"));
                chart.Children.Add(Row(T(d.ToString("MMM",Pl),13,Muted),Row(Bar(value,max),T(Money(value),13,Ink,true)),"42,*"));
            }
            Add(Card(chart));
        }
    }
    void Settlement(string period){
        var list=data.Purchases(period).ToList();
        if(list.Count==0)return;
        var paid=list.Sum(i=>i.Amount);
        decimal share=list.Sum(i=>i.Purchase!.First(i.Amount));
        decimal due=data.Balance(period);
        var missing=list.Count(i=>i.Amount==0);
        var card=Stack(T("Podział zakupów",17,Ink,true),T("Udział w kosztach",13,Muted),
            Row(T("Remik"),T(Money(share),15,Ink,true)),Bar(share,paid),
            Row(T("Wiktoria"),T(Money(paid-share),15,Ink,true)),Bar(paid-share,paid,"#A28BE8"),
            T(due==0?"Udziały są wyrównane":(due>0?"Wiktoria zwraca Remikowi ":"Remik zwraca Wiktorii ")+Money(Math.Abs(due)),15,Green,true),
            T("Zakładamy, że kupujący zapłacił całość. Bez rachunków i późniejszych zwrotów.",13,Muted));
        if(missing>0)card.Children.Add(T("Bez ceny • "+missing,14,Red));
        Add(Card(card));
    }
    void Products(){
        Heading("Lista zakupów");
        Add(MainButton("+ Dodaj produkt",()=>Edit(Buy)));
        var search=Input("","Szukaj produktu lub kategorii");Add(search);
        var results=Stack();results.Spacing=12;Add(results);
        void Filter(){
            results.Children.Clear();
            var groups=data.Get(Buy).Where(i=>(i.Name+" "+i.Category).Contains(search.Text?.Trim()??"",StringComparison.CurrentCultureIgnoreCase))
                .OrderBy(i=>i.Name).GroupBy(i=>i.Category).OrderBy(g=>g.Key);
            if(!groups.Any())results.Children.Add(Card(T("Brak produktów na liście.",14,Muted)));
            foreach(var group in groups){
                results.Children.Add(T(group.Key+" · "+group.Count(),17,Green,true));
                foreach(var e in group){
                    results.Children.Add(Card(Stack(Row(T(e.Name,17,Ink,true),T(Qty(e),16,Green,true)),
                        Row(MainButton("Kupione",()=>{
                            var today=DateOnly.FromDateTime(DateTime.Now);
                            Save(h=>h.Checkout(e,App.Actor,today),()=>{
                                month=new DateTime(today.Year,today.Month,1);
                                lastBought=e.Id;
                            });
                        }),B("Edytuj",()=>Edit(Buy,e))))));
                }
            }
        }
        if(data.Items.Find(i=>i.Id==lastBought && i.Purchase!=null) is {} recent)
            Add(Card(Row(T("Kupiono • "+recent.Name,14,Green,true),B("Dodaj cenę",()=>PurchaseForm(recent))),Mist));
        search.TextChanged+=(_,_)=>Filter();Filter();
    }
    string lastBought="";
    void History(){
        Heading("Kupione");
        Add(MainButton("+ Dodaj zakup",()=>PurchaseForm()));
        var list=data.Purchases(M).OrderByDescending(i=>i.Purchase!.Date).ThenByDescending(i=>data.Items.IndexOf(i)).ToList();
        if(list.Count==0){Add(Card(T("Nie ma jeszcze zakupów w tym miesiącu.",14,Muted)));return;}
        Add(Card(Row(T("Razem • "+list.Count,15,Muted),T(Money(list.Sum(i=>i.Amount)),20,Green,true))));
        var search=Input("","Szukaj po nazwie, kategorii lub osobie");Add(search);
        var results=Stack();Add(results);
        void Filter(){
            results.Children.Clear();
            foreach(var i in list.Where(e=>(e.Name+" "+e.Category+" "+Who(e)).Contains(search.Text?.Trim()??"",StringComparison.CurrentCultureIgnoreCase)))
                results.Children.Add(ReceiptView(i));
            if(results.Children.Count==0)results.Children.Add(T("Brak wyników.",14,Muted));
        }
        search.TextChanged+=(_,_)=>Filter();Filter();
        Settlement(M);
    }
    void ReceiptCard(Entry i)=>Add(ReceiptView(i));
    Control ReceiptView(Entry i){
        var r=i.Purchase!;
        decimal a=r.First(i.Amount);
        var card=Stack(Row(T(i.Name,17,Ink,true),T(i.Amount==0?"Bez ceny":Money(i.Amount),16,i.Amount==0?Red:Green,true)),
            T(r.Date.ToString("dd.MM.yyyy")+" · "+Who(i)+" · "+i.Category,14,Muted));
        if(i.Unit!="")card.Children.Add(T(Num(r.Quantity)+" "+i.Unit,14,Muted));
        if(i.Amount>0)card.Children.Add(T("Remik "+Money(a)+"  ·  Wiktoria "+Money(i.Amount-a),14));
        foreach(var line in r.Parts)card.Children.Add(Row(T(line.Name+" · "+Owner(line.Percent),13,Muted),T(Money(line.Amount),13)));
        card.Children.Add(B(i.Amount==0?"Dodaj cenę i podział":"Edytuj zakup",()=>PurchaseForm(i)));
        return Card(card);
    }
    static string Owner(int percent)=>percent switch{100=>"Remik",0=>"Wiktoria",_=>"Po połowie"};
    static decimal Price(string? text){
        if(!decimal.TryParse(text?.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var amount)
            || amount<=0 || amount>999999999 || Math.Round(amount,2)!=amount)
            throw new InvalidOperationException("Podaj dodatnią kwotę z dokładnością do grosza.");
        return amount;
    }
    void PurchaseForm(Entry? old=null){
        Form(old==null?"Nowy zakup":"Zakup");
        var prev=old?.Purchase;
        var buyer=prev?.Buyer??App.Actor;
        Add(T("Zakup zapisany na konto • "+Person(buyer),14,Muted,true));
        var name=Field("Nazwa",old?.Name??"","np. Kolacja w restauracji");
        var today=DateOnly.FromDateTime(DateTime.Today);
        var chosen=prev?.Date??(House.Period(today)==M?today:DateOnly.FromDateTime(month));
        var date=Field("Data zakupu",chosen.ToString("dd.MM.yyyy"),"DD.MM.RRRR");
        var cat=Field("Kategoria",old?.Category??"","np. Restauracje");
        var jars=new List<Entry>();
        var jar=Select("Skarbonka",["Poza skarbonkami"],0);
        bool ReadDate(out DateOnly d)=>DateOnly.TryParseExact(date.Text?.Trim(),["dd.MM.yyyy","d.M.yyyy","yyyy-MM-dd"],CultureInfo.InvariantCulture,DateTimeStyles.None,out d);
        void LoadJars(){
            var selected=jar.SelectedIndex>0?jars[jar.SelectedIndex-1].Id:old?.Parent;
            jars=ReadDate(out var d)?data.Get(Jar,House.Period(d)).ToList():[];
            jar.ItemsSource=new[]{"Poza skarbonkami"}.Concat(jars.Select(j=>j.Name)).ToArray();
            jar.SelectedIndex=1+jars.FindIndex(j=>j.Id==selected);
        }
        LoadJars();date.TextChanged+=(_,_)=>LoadJars();
        var type=Select("Jak dzielicie koszt?",["Procentowo","Według pozycji"],prev?.Parts.Count>0?1:0);
        var amount=Input(old is {Amount:>0}?Num(old.Amount):"","0,00");
        var slider=new Slider{Minimum=0,Maximum=100,Value=prev?.Percent??50,TickFrequency=1,IsSnapToTickEnabled=true,MinHeight=44};
        var percent=T("",15,Green,true);
        var ratio=Stack(T("Kwota zakupu (zł)",14,Muted,true),amount,percent,slider,
            Row(B("Tylko Remik",()=>slider.Value=100),B("Tylko Wiktoria",()=>slider.Value=0),"*,*"),
            B("Po połowie",()=>slider.Value=50));
        var lines=Stack();
        var rows=new List<(TextBox name,TextBox cost,ComboBox owner)>();
        var summary=T("",15,Green,true);
        var error=T("",14,Red);
        List<Part> ReadParts()=>rows.Select(x=>new Part(x.name.Text?.Trim()??"",Price(x.cost.Text),x.owner.SelectedIndex switch{1=>100,2=>0,_=>50})).ToList();
        (Receipt r,decimal total) Calculate(){
            var parts=type.SelectedIndex==1?ReadParts():new List<Part>();
            var total=type.SelectedIndex==1?parts.Sum(x=>x.Amount):Price(amount.Text);
            var receipt=new Receipt(chosen,buyer,prev?.Quantity??1,(int)Math.Round(slider.Value),parts);
            return (receipt,total);
        }
        void Refresh(){
            percent.Text=$"Remik {slider.Value:0}%   ·   Wiktoria {100-slider.Value:0}%";
            try{
                var (r,total)=Calculate();var a=r.First(total);
                summary.Text=$"Suma   {Money(total)}\nRemik   {Money(a)}\nWiktoria   {Money(total-a)}";
            }catch(InvalidOperationException){summary.Text="Wpisz kwoty, aby zobaczyć podział.";}
        }
        void NewRow(Part? part=null){
            var n=Input(part?.Name??"","np. Pizza");
            var cost=Input(part==null?"":Num(part.Amount),"Kwota w zł");
            var owner=new ComboBox{ItemsSource=new[]{"Po połowie","Remik","Wiktoria"},SelectedIndex=part?.Percent switch{100=>1,0=>2,_=>0},
                HorizontalAlignment=HorizontalAlignment.Stretch,MinHeight=45};
            var block=Stack(n,Row(cost,owner,"*,*"));rows.Add((n,cost,owner));
            var card=Card(block);lines.Children.Add(card);
            block.Children.Add(B("Usuń pozycję",()=>{
                if(rows.Count==1){n.Text="";cost.Text="";return;}
                rows.Remove((n,cost,owner));lines.Children.Remove(card);Refresh();
            },White,Red,13));
            cost.TextChanged+=(_,_)=>Refresh();owner.SelectionChanged+=(_,_)=>Refresh();
        }
        if(prev?.Parts.Count>0)foreach(var part in prev.Parts)NewRow(part);else NewRow();
        var details=Stack(T("Każdą pozycję przypisz osobie albo podziel po połowie. Suma liczy się automatycznie.",14,Muted),lines,B("+ Dodaj pozycję",()=>{NewRow();Refresh();}));
        void Switch(){ratio.IsVisible=type.SelectedIndex==0;details.IsVisible=!ratio.IsVisible;Refresh();}
        type.SelectionChanged+=(_,_)=>Switch();amount.TextChanged+=(_,_)=>Refresh();slider.ValueChanged+=(_,_)=>Refresh();
        Add(ratio);Add(details);Add(Card(summary));Switch();Add(error);
        Add(MainButton("Zapisz zakup",()=>{
            if(!ReadDate(out var d)){error.Text="Podaj datę w formacie DD.MM.RRRR.";return;}
            Save(h=>{
                var (receipt,total)=Calculate();
                var category=cat.Text?.Trim();
                var e=new Entry(Expense,name.Text?.Trim()??"",total,House.Period(d),buyer,
                    jar.SelectedIndex>0?jars[jar.SelectedIndex-1].Id:"",string.IsNullOrEmpty(category)?"Inne":category,old?.Unit??"")
                    {Purchase=receipt with {Date=d}};
                return h.Put(old==null?e:e with {Id=old.Id});
            },()=>{month=new DateTime(d.Year,d.Month,1);tab=3;});
        }));
        if(old!=null){
            void Confirm(bool back){
                if(formRevision!=revision){note.Text="Dane się zmieniły. Wróć i sprawdź wpis.";return;}
                Form(back?"Cofnąć zakup?":"Usunąć zakup?");
                Add(T(old.Name+" · "+Money(old.Amount)));
                Add(T("Kwota zniknie z wydatków."+(back?" Produkt wróci na listę bez ceny i podziału.":"")));
                Add(B("Potwierdź",()=>Save(h=>back?h.Undo(old):h.Remove(old)),"#FFE8E1",Red));
            }
            if(old.Unit!="")Add(B("Przywróć na listę zakupów",()=>Confirm(true)));
            Add(B("Usuń zakup",()=>Confirm(false),White,Red));
        }
    }
    TextBox Field(string label,string value,string hint=""){
        var t=Input(value,hint);
        Add(Stack(T(label,14,Muted,true),t));return t;
    }
    ComboBox Select(string title,string[] values,int index){
        var b=new ComboBox{ItemsSource=values,SelectedIndex=Math.Max(0,index),MinHeight=45,HorizontalAlignment=HorizontalAlignment.Stretch};
        Add(Stack(T(title,14,Muted,true),b));return b;
    }
    void Profile(){
        if(busy||!loaded)return;
        Form("Nasz dom");
        Add(Card(Stack(T("Zalogowano jako",13,Muted),T(Person(App.Actor),22,Green,true),
            T("Kupujący jest ustalany na podstawie konta Google.",14,Muted))));
        Add(MainButton(App.Dark?"Włącz jasny motyw":"Włącz ciemny motyw",()=>{
            App.Dark=!App.Dark;
            Application.Current!.RequestedThemeVariant=App.Dark?ThemeVariant.Dark:ThemeVariant.Light;
            App.ChangeTheme(App.Dark);
            BuildShell();Go(tab);
        }));
        if(data.Get(Stock).Any())Add(B("Archiwum dawnych zapasów",()=>{
            Form("Archiwum");
            foreach(var e in data.Get(Stock)) Add(Card(Row(T(e.Name),T(Qty(e)))));
        }));
        if(mode!="local")Add(B("Wyloguj się",App.Exit));
    }
    void Edit(Kind kind,Entry? old=null,Entry? source=null){
        if(kind==Expense && old==null){PurchaseForm();return;}
        string[] titles=["Wpłata","Skarbonka","Rachunek","Wydatek","Zakupy","Zapasy","Cel","Oszczędności"];
        Form(titles[(int)kind]);
        bool product=kind==Buy;
        if(!product && kind!=Goal)Add(T(old?.Month??M,14,Muted));
        var name=kind is Income or Saving?null:Field("Nazwa",old?.Name??source?.Name??"",product?"np. Makaron nitki":"");
        var amount=Field(product?"Ilość":kind==Jar?"Limit miesięczny (zł)":kind==Goal?"Kwota docelowa (zł)":"Kwota (zł)",old!=null?Num(old.Amount):product?"1":"","0,00");
        string[] units=["szt.","kg","g","l","ml","opak.","but.","rol."];
        var unit=product?Select("Jednostka",units,Array.IndexOf(units,old?.Unit??source?.Unit)):null;
        var category=product?Field("Kategoria",old?.Category??source?.Category??"","np. Spożywcze"):null;
        if(product){
            var categories=new WrapPanel();
            foreach(var c in data.Items.Select(i=>i.Category).Where(x=>x!="").Concat(["Spożywcze","Dom","Pies"]).Distinct().Take(8)){
                var chip=B(c,()=>category!.Text=c,White,Green,13);chip.Margin=new(0,0,5,5);categories.Children.Add(chip);
            }
            Add(categories);
        }
        string Key()=>(name?.Text??"").Trim();
        string Unit()=>unit?.SelectedItem?.ToString()??"";
        var person=kind is Income or Expense or Bill or Saving?Select(kind==Income?"Kto wpłaca?":"Kto płaci?",["Razem",..data.People],int.TryParse(old?.Person,out var p)?p:kind==Bill?0:int.Parse(App.Actor)):null;
        var day=kind==Bill?Field("Dzień płatności (1–31)",old?.Day.ToString()??"10"):null;
        var jars=data.Get(Jar,M).ToList();
        var jar=kind is Bill or Expense?Select("Z której skarbonki?",["Poza skarbonkami",..jars.Select(i=>i.Name)],jars.FindIndex(i=>i.Id==old?.Parent)+1):null;
        Add(MainButton("Zapisz",()=>Save(h=>{
            if(!decimal.TryParse(amount.Text?.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var value)||
                value>999999999 || Math.Round(value,product?3:2)!=value)throw new InvalidOperationException("Sprawdź kwotę lub ilość i liczbę cyfr po przecinku.");
            int d=0;
            if(day!=null && (!int.TryParse(day.Text,out d)||d<1||d>31))throw new InvalidOperationException("Wpisz dzień od 1 do 31.");
            var cat=category?.Text?.Trim()??"";
            var item=new Entry(kind,kind==Income?"Wpłata":kind==Saving?"Odłożono • "+(source?.Name??h.Items.Find(i=>i.Id==old?.Parent)?.Name):Key(),value,
                product||kind==Goal?"":old?.Month??M,person?.SelectedIndex.ToString()??"",
                kind==Saving?old?.Parent??source!.Id:jar is {SelectedIndex:>0}?jars[jar.SelectedIndex-1].Id:"",
                product&&cat==""?"Inne":cat,Unit(),d,old?.Paid??false);
            return h.Put(old==null?item:item with {Id=old.Id});
        })));
        if(old!=null)Add(B("Usuń wpis",()=>{
            if(formRevision!=revision){note.Text="Dane się zmieniły. Wróć i sprawdź wpis.";return;}
            Form("Usunąć wpis?");Add(T(old.Name+" • "+(product?Qty(old):Money(old.Amount))));
            Add(B("Tak, usuń",()=>Save(h=>h.Remove(old)),"#FFE8E1",Red));
        },White,Red));
    }
}
