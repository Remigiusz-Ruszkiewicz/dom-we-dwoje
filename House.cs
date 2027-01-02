using System.Text.Json;
using System.Text.Json.Serialization;

namespace Dom;

public enum Kind { Income, Jar, Bill, Expense, Buy, Stock, Goal, Saving }
public record Part(string Name, decimal Amount, int Percent);
public record Receipt(DateOnly Date, string Buyer, decimal Quantity, int Percent, List<Part> Parts)
{
    public decimal First(decimal total) => Parts.Count==0 ? Share(total,Percent) : Parts.Sum(p=>Share(p.Amount,p.Percent));
    public static decimal Share(decimal amount,int percent)=>Math.Round(amount*percent/100m,2,MidpointRounding.AwayFromZero);
    public void Validate(decimal total)
    {
        if(Buyer is not ("1" or "2") || Quantity<=0 || Date==default || Percent is <0 or >100 ||
            total<0 || total!=Math.Round(total,2) || Parts.Any(p=>p.Amount<=0 || p.Amount!=Math.Round(p.Amount,2) ||
            string.IsNullOrWhiteSpace(p.Name) || p.Percent is <0 or >100))
            throw new InvalidOperationException("Sprawdź kwoty, nazwy pozycji i podział.");
        if(Parts.Count!=0 && Parts.Sum(p=>p.Amount)!=total)
            throw new InvalidOperationException("Suma pozycji musi być równa kwocie zakupu.");
    }
}
public record Entry(Kind Type, string Name, decimal Amount, string Month = "", string Person = "",
    string Parent = "", string Category = "", string Unit = "", int Day = 0, bool Paid = false)
{
    public Receipt? Purchase {get;init;}
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Key() => string.Join(" ",Name.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)).Normalize().ToUpperInvariant();
}

public record House
{
    public List<Entry> Items { get; init; } = [];
    public string[] People { get; init; } = ["Remik","Wiktoria"];
    public IEnumerable<Entry> Get(Kind type,string month="") => Items.Where(i=>i.Type==type && (month=="" || i.Month==month));
    public decimal Sum(Kind type,string month="") => Get(type,month).Sum(i=>i.Amount);
    public decimal Available(string m) => Sum(Kind.Income,m)-Sum(Kind.Expense,m)-Sum(Kind.Bill,m)-Sum(Kind.Saving,m);
    public decimal Used(string parent) => Items.Where(i=>i.Parent==parent).Sum(i=>i.Amount);
    public Entry? Match(Entry item,Kind type) => Get(type).FirstOrDefault(i=>i.Key()==item.Key() && i.Unit==item.Unit);
    public House Remove(Entry item)
    {
        if(Items.Any(i=>i.Parent==item.Id)) throw new InvalidOperationException("Najpierw przenieś lub usuń powiązane wpisy.");
        return this with { Items=Items.Where(i=>i.Id!=item.Id).ToList() };
    }
    public House Put(Entry item)
    {
        if(item.Purchase is { } receipt){
            receipt.Validate(item.Amount);
            if(item.Type!=Kind.Expense || item.Month!=Period(receipt.Date) || item.Person!=receipt.Buyer)
                throw new InvalidOperationException("Nieprawidłowa data lub kupujący.");
        }
        if(item.Amount<0 || (item.Amount==0 && item.Type!=Kind.Stock && item.Purchase==null) || string.IsNullOrWhiteSpace(item.Name))
            throw new InvalidOperationException("Podaj nazwę i poprawną ilość lub kwotę.");
        if(item.Parent!="" && !Items.Any(i=>i.Id==item.Parent && (item.Type==Kind.Saving ? i.Type==Kind.Goal : i.Type==Kind.Jar && i.Month==item.Month)))
            throw new InvalidOperationException("Wybierz istniejącą skarbonkę.");
        if(item.Type is Kind.Buy or Kind.Stock or Kind.Jar or Kind.Goal &&
           Get(item.Type,item.Month).Any(i=>i.Id!=item.Id && i.Key()==item.Key() && i.Unit==item.Unit))
            throw new InvalidOperationException("Taki wpis już istnieje. Zmień jego ilość lub nazwę.");
        return this with { Items=[..Items.Where(i=>i.Id!=item.Id),item] };
    }
    public static string Period(DateOnly d)=>d.ToString("yyyy-MM",System.Globalization.CultureInfo.InvariantCulture);
    public House Checkout(Entry entry,string buyer,DateOnly date)
    {
        if(entry.Type!=Kind.Buy || !Items.Contains(entry)) throw new InvalidOperationException("Lista już się zmieniła.");
        var receipt=new Receipt(date,buyer,entry.Amount,50,[]);
        return Put(entry with {Type=Kind.Expense,Month=Period(date),Person=buyer,Amount=0,Purchase=receipt});
    }
    public House Undo(Entry item)
    {
        if(item.Purchase is not {} receipt || !Items.Contains(item))throw new InvalidOperationException("Zakup już się zmienił.");
        return Put(item with {Type=Kind.Buy,Purchase=null,Month="",Person="",Parent="",Amount=receipt.Quantity});
    }
    public IEnumerable<Entry> Purchases(string period)=>Items.Where(i=>i.Purchase!=null && i.Month.StartsWith(period,StringComparison.Ordinal));
    public decimal Total(Kind type,string period)=>Get(type).Where(i=>i.Month.StartsWith(period,StringComparison.Ordinal)).Sum(i=>i.Amount);
    public decimal Spent(string period)=>Total(Kind.Expense,period)+Get(Kind.Bill).Where(i=>i.Paid && i.Month.StartsWith(period,StringComparison.Ordinal)).Sum(i=>i.Amount);
    public decimal Balance(string period)=>Purchases(period).Sum(i=>(i.Purchase!.Buyer=="1"?i.Amount:0)-i.Purchase.First(i.Amount));
    public House CopyPlan(string from,string to)
    {
        var next=this;
        var ids=new Dictionary<string,string>{{"",""}};
        foreach(var jar in Get(Kind.Jar,from)){
            var dest=next.Get(Kind.Jar,to).FirstOrDefault(i=>i.Key()==jar.Key()) ?? jar with {Id=Guid.NewGuid().ToString("N"),Month=to};
            ids[jar.Id]=dest.Id;
            next=next.Put(dest);
        }
        foreach(var bill in Get(Kind.Bill,from))
            if(!next.Get(Kind.Bill,to).Any(i=>i.Key()==bill.Key() && i.Day==bill.Day))
                next=next.Put(bill with {Id=Guid.NewGuid().ToString("N"),Month=to,Parent=ids[bill.Parent],Paid=false});
        return next;
    }
    public string Encode()=>JsonSerializer.Serialize(this,DataJson.Default.House);
    public static House Decode(string s)=>s=="" ? new() : JsonSerializer.Deserialize(s,DataJson.Default.House)!;
}
[JsonSerializable(typeof(House))]
internal partial class DataJson : JsonSerializerContext {}
