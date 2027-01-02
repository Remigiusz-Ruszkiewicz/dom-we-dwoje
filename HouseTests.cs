using Dom;
using static Dom.Kind;
void Check(bool ok,string name){
    if(!ok)throw new Exception(name);
    Console.WriteLine("OK "+name);
}
void Reject(Action work,string name){
    try{work();}catch(InvalidOperationException){Check(true,name);return;}
    throw new Exception(name);
}
const string m="2027-01",n="2027-02";
var jar=new Entry(Jar,"Dom",1500,m);
var bill=new Entry(Bill,"Prąd",231.57m,m,"1",jar.Id,Day:31);
var goal=new Entry(Goal,"Urlop",5000);
var h=new House().Put(jar).Put(bill).Put(goal).Put(new(Income,"A",1200,m)).Put(new(Income,"B",800,m))
    .Put(new(Expense,"Obiad",68.43m,m,"2",jar.Id)).Put(new(Saving,"Urlop",100,m,"1",goal.Id));
Check(h.Available(m)==1600 && h.Used(jar.Id)==300 && h.Used(goal.Id)==100,"budżet i cele");
h=h.Put(bill with{Paid=true});
Check(h.Available(m)==1600,"bez podwójnego obciążenia");
Reject(()=>h.Remove(jar),"powiązania");
h=h.CopyPlan(m,n).CopyPlan(m,n);
Check(h.Get(Bill,n).Single().Paid==false && h.Used(h.Get(Jar,n).Single().Id)==231.57m && h.Sum(Income,n)==0,"kopiowanie");
var item=new Entry(Buy,"Sól",0.5m,Unit:"kg");
h=h.Put(new(Stock,"sól",3,Unit:"kg")).Put(item);
Reject(()=>h.Put(new(Buy," SÓL ",2,Unit:"kg")),"duplikat");
var date=new DateOnly(2027,1,2);
h=h.Checkout(item,"1",date);
var bought=h.Purchases(m).Single();
Check(!h.Get(Buy).Any() && h.Get(Stock).Single().Amount==3 && bought.Purchase!.Quantity==0.5m && bought.Person=="1" && h.Available(m)==1600,"kupione bez ceny i zachowane archiwum");
Reject(()=>h.Checkout(item,"2",date),"powtórne kupienie");
h=h.Put(bought with{Amount=100,Purchase=bought.Purchase! with{Percent=60}});
Check(h.Balance(m)==40 && h.Available(m)==1500 && h.Spent("2027")==400,"podział 60/40, rok i miesiąc");
var bill2=new Receipt(date,"2",1,50,[new("Zupa",20,100),new("Pizza",50,0),new("Woda",9.99m,50)]);
var dinner=new Entry(Expense,"Obiad w restauracji",79.99m,m,"2",Category:"Restauracje"){Purchase=bill2};
h=h.Put(dinner);
Check(h.Balance(m)==15 && h.Spent(m)==479.99m && h.Spent(n)==0,"rachunek dzielony po pozycjach i zaokrąglenie groszy");
Reject(()=>h.Put(dinner with {Amount=100}),"niezgodna suma");
Reject(()=>h.Put(dinner with {Month=n}),"niezgodny miesiąc");
Check(h.Undo(h.Purchases(m).First()).Get(Buy).Single().Amount==0.5m,"cofnięcie zakupu");
Check(House.Decode(h.Encode()).Encode()==h.Encode(),"zapis i odczyt");
Check(h.Put(new(Buy,"Makaron nitki",3)).Get(Buy).Single().Name=="Makaron nitki","nazwa ze spacją");
