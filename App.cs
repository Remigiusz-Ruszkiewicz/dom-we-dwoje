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
    public static Action Exit = ()=>{};
    public override void Initialize(){
        Styles.Add(new FluentTheme());
        RequestedThemeVariant=ThemeVariant.Light;
    }
    public override void OnFrameworkInitializationCompleted(){
        var view=new Home();
        if(ApplicationLifetime is ISingleViewApplicationLifetime web){
            // The browser host already accounts for all four iOS safe-area insets.
            TopLevel.SetAutoSafeAreaPadding(view,false);
            web.MainView=view;
        }
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow=new Window{Title="Razem • Podgląd lokalny",Width=406,Height=820,Content=view};
        base.OnFrameworkInitializationCompleted();
    }
}

public class Home : UserControl
{
    const string Ink="#182F32", Green="#126756", Mist="#E3F2EC", Muted="#50676A", Red="#AF3F2A", White="#FFFFFF";
    static readonly CultureInfo Pl=new("pl-PL");
    static IBrush C(string hex)=>Brush.Parse(hex);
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
    static Button MainButton(string s,Action click)=>B(s,click,Green,White);
    readonly StackPanel body=new(){Spacing=12,Margin=new(16,8,16,24)};
    readonly ScrollViewer scroll=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxWidth=610};
    readonly TextBlock status=T("Łączenie…",12);
    readonly TextBlock note=T("",14,Red,true);
    readonly UniformGrid nav=new(){Rows=1,Columns=5,HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new(0,5)};
    readonly string[] tabs=["Start","Budżet","Zakupy","Zapasy","Cele"];
    readonly string[] icons=["M3 11L12 3 21 11V21H15V14H9V21H3Z","M3 6H21V20H3Z M3 6L17 2V6 M21 11H15V15H21","M2 3H5L8 16H19L22 7H6 M8 20H11 M17 20H20","M3 4H21V9H3Z M5 9V21H19V9 M10 13H14","M12 2A10 10 0 1 1 11.99 2 M12 7A5 5 0 1 1 11.99 7 M12 12L22 2"];
    House data=new();
    DateTime month=new(DateTime.Today.Year,DateTime.Today.Month,1);
    string M=>month.ToString("yyyy-MM",CultureInfo.InvariantCulture);
    string revision="",formRevision="",mode="";
    bool editing,busy,loaded;
    int tab;
    string Who(Entry e)=>e.Person switch{"1"=>data.People[0],"2"=>data.People[1],_=>"Razem"};
    public Home(){
        Background=C("#F3F6F4");
        HorizontalContentAlignment=HorizontalAlignment.Stretch;
        VerticalContentAlignment=VerticalAlignment.Stretch;
        var root=new Grid{RowDefinitions=new("Auto,*,Auto")};
        var top=Stack(Row(Row(T("razem.",24,Green,true),status),B("Profil",Profile,White)),note);
        top.MaxWidth=578;
        note.IsVisible=false;
        note.PropertyChanged+=(_,e)=>{if(e.Property==TextBlock.TextProperty)note.IsVisible=!string.IsNullOrEmpty(note.Text);};
        top.Margin=new(16,10,16,0);
        root.Children.Add(top);scroll.Content=body;Grid.SetRow(scroll,1);root.Children.Add(scroll);
        var foot=new Border{Child=nav,Background=C(White),BorderBrush=C("#DFE8E3"),BorderThickness=new(0,1,0,0)};Grid.SetRow(foot,2);root.Children.Add(foot);Content=root;
        App.Connect(Receive);
    }
    void Receive(string json,string version,string state){
        mode=state;
        status.Text=state switch{"live"=>"● Na żywo","local"=>"● Tylko lokalnie","denied"=>"Brak dostępu",_=>"Offline • bez zapisu"};
        status.Foreground=C(state is "live" or "local"?Green:Red);
        if(version=="")return;
        if(loaded && revision==version)return;
        data=House.Decode(json);revision=version;loaded=true;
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
    async void Save(Func<House,House> change){
        if(busy)return;
        if(!loaded || mode is not ("live" or "local")){note.Text="Poczekaj na połączenie z bazą.";return;}
        if(editing && formRevision!=revision){note.Text="Dane się zmieniły. Wróć i ponów operację.";return;}
        try{
            var next=change(data);
            busy=true;body.IsEnabled=false;note.Text="Zapisywanie…";
            string result=await App.Write(revision,next.Encode());
            if(result!="ok"){note.Text=result;return;}
            busy=false;Go(tab);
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
            var label=T(tabs[i],12,color,true);label.HorizontalAlignment=HorizontalAlignment.Center;
            var content=Stack(icon,label);content.Spacing=3;button.Content=content;button.Padding=new(0,6);button.Margin=new(2,0);button.MinWidth=0;
            nav.Children.Add(button);
        }
        if(tab<2){
            var title=T(Pl.TextInfo.ToTitleCase(month.ToString("MMMM yyyy",Pl)),18,Ink,true);title.HorizontalAlignment=HorizontalAlignment.Center;
            Add(Row(B(" ‹ ",()=>{month=month.AddMonths(-1);Draw();}),Row(title,B(" › ",()=>{month=month.AddMonths(1);Draw();})),"Auto,*"));
        }
        switch(tab){
            case 0:Overview();break;
            case 1:Budget();break;
            case 2:Products(Buy);break;
            case 3:Products(Stock);break;
            case 4:Goals();break;
        }
    }
    void Overview(){
        var bills=data.Get(Bill,M).Where(i=>!i.Paid).OrderBy(i=>i.Day).ToList();
        var hero=Stack(T("Po rachunkach, wydatkach i oszczędnościach",13,"#C5E7D7"),
            T(Money(data.Available(M)),29,White,true),
            T("Wpłaty   "+Money(data.Sum(Income,M)),15,White),
            T("Do opłacenia   "+Money(bills.Sum(i=>i.Amount)),15,White),
            B("+  Dodaj wydatek",()=>Edit(Expense),"#D5F5AD",Ink));
        hero.Spacing=9;Add(Card(hero,"#124E46"));
        Add(Row(B("Wpłata",()=>Edit(Income)),B("Rachunek",()=>Edit(Bill)),"*,*"));
        Heading("Do zrobienia");
        Add(Card(Row(Stack(T("Lista zakupów",16,Ink,true),T($"Do kupienia • {data.Get(Buy).Count()}",14,Muted)),B("Otwórz",()=>Go(2)))));
        if(!bills.Any())Add(Card(T("Brak rachunków do opłacenia w tym miesiącu.",14,Muted)));
        foreach(var i in bills)Line(i);
        if(!data.Items.Any() && data.People[0]=="Osoba 1")
            Add(Card(Row(T("Kto tworzy Wasz dom?",15,Ink,true),B("Ustaw imiona",Profile))));
    }
    void Budget(){
        decimal free=data.Sum(Income,M)-data.Sum(Jar,M)-data.Sum(Saving,M)-data.Items.Where(i=>i.Month==M && i.Parent=="" && i.Type is Bill or Expense).Sum(i=>i.Amount);
        Add(Card(Stack(T("Poza skarbonkami • po odjęciu limitów",13,Muted),T(Money(free),24,free<0?Red:Green,true),
            T("Po wszystkich zobowiązaniach zostaje "+Money(data.Available(M)),14))));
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
            T(Money(used)+"  /  "+Money(e.Amount)),new ProgressBar{Value=(double)Math.Min(100,100*used/e.Amount),Height=8,Foreground=C(left<0&&!goal?Red:Green),Background=C(Mist)},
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
    void Products(Kind kind){
        var shopping=kind==Buy;
        Heading(shopping?"Lista zakupów":"Domowe zapasy");
        Add(MainButton("+ Dodaj produkt",()=>Edit(kind)));
        var search=new TextBox{Watermark="Szukaj produktu lub kategorii",MinHeight=46};
        Add(search);
        var results=Stack();results.Spacing=12;Add(results);
        void Filter(){
            results.Children.Clear();
            var groups=data.Get(kind).Where(i=>(i.Name+" "+i.Category).Contains(search.Text?.Trim()??"",StringComparison.CurrentCultureIgnoreCase)).OrderBy(i=>i.Name).GroupBy(i=>i.Category).OrderBy(g=>g.Key);
            if(!groups.Any())results.Children.Add(Card(T("Brak produktów. Dodaj pierwszy lub zmień wyszukiwanie.",14,Muted)));
            foreach(var group in groups){
                results.Children.Add(T(group.Key+" · "+group.Count(),17,Green,true));
                foreach(var e in group){
                    var card=Stack(Row(T(e.Name,17,Ink,true),T(Qty(e),16,Green,true)));
                    var stock=data.Match(e,Stock);
                    if(shopping){
                        card.Children.Add(T("Kupuje • "+Who(e)+(stock!=null?"   |   W domu "+Qty(stock):""),14,Muted));
                        card.Children.Add(Row(MainButton("Kupione → zapasy",()=>Save(h=>h.Buy(e))),B("Edytuj",()=>Edit(kind,e))));
                    }else{
                        var planned=data.Match(e,Buy);
                        if(planned!=null)card.Children.Add(T("Na liście • "+Qty(planned),14,Green));
                        card.Children.Add(Row(B(planned==null?"+ Do zakupów":"Na liście",()=>Edit(Buy,planned,e)),B("Edytuj",()=>Edit(kind,e))));
                    }
                    results.Children.Add(Card(card));
                }
            }
        }
        search.TextChanged+=(_,_)=>Filter();Filter();
    }
    TextBox Field(string label,string value,string hint=""){
        var t=new TextBox{Text=value,Watermark=hint,MaxLength=60,MinHeight=45,FontSize=16};
        Add(Stack(T(label,14,Muted,true),t));return t;
    }
    ComboBox Select(string title,string[] values,int index){
        var b=new ComboBox{ItemsSource=values,SelectedIndex=Math.Max(0,index),MinHeight=45,HorizontalAlignment=HorizontalAlignment.Stretch};
        Add(Stack(T(title,14,Muted,true),b));return b;
    }
    void Profile(){
        if(busy||!loaded)return;
        Form("Nasz dom");
        var first=Field("Pierwsza osoba",data.People[0]);var second=Field("Druga osoba",data.People[1]);
        Add(MainButton("Zapisz imiona",()=>Save(h=>{
            string a=first.Text!.Trim(),b=second.Text!.Trim();
            if(a==""||b==""||a==b)throw new InvalidOperationException("Podaj dwa różne imiona.");
            return h with {People=[a,b]};
        })));
        if(mode!="local")Add(B("Wyloguj się",App.Exit));
    }
    void Edit(Kind kind,Entry? old=null,Entry? source=null){
        string[] titles=["Wpłata","Skarbonka","Rachunek","Wydatek","Zakupy","Zapasy","Cel","Oszczędności"];
        Form(titles[(int)kind]);
        bool product=kind is Buy or Stock;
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
        var warning=T("",14,Red,true);
        string Key()=>(name?.Text??"").Trim();
        string Unit()=>unit?.SelectedItem?.ToString()??"";
        Entry? Existing()=>data.Match(new(Buy,Key(),1,Unit:Unit()),Stock);
        if(kind==Buy){
            void Check()=>warning.Text=Existing() is { } e ? "W domu jest już "+Qty(e)+". Sprawdź, czy potrzebujesz więcej.":"";
            name!.TextChanged+=(_,_)=>Check();unit!.SelectionChanged+=(_,_)=>Check();Check();Add(warning);
        }
        var person=kind is Income or Expense or Bill or Buy or Saving?Select(kind==Buy?"Kto kupuje?":kind==Income?"Kto wpłaca?":"Kto płaci?",["Razem",..data.People],int.TryParse(old?.Person,out var p)?p:0):null;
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
