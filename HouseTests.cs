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
h=h.Buy(item);
Check(!h.Get(Buy).Any() && h.Get(Stock).Single().Amount==3.5m,"zapasy");
Reject(()=>h.Buy(item),"powtórne kupienie");
Check(House.Decode(h.Encode()).Encode()==h.Encode(),"zapis i odczyt");
