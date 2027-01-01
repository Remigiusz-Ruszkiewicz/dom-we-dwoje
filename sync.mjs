export function update(expected,payload){
    return current=>{
        if(String(current?.rev??0)!==expected)return;
        return {rev:(current?.rev??0)+1,payload};
    };
}
