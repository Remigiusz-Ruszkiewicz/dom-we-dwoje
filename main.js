import {update} from './sync.mjs';
const $=s=>document.querySelector(s), form=$('form'), msg=$('p'), out=$('#out'), gate=$('main');
function error(message){
    gate.hidden=false;out.hidden=true;msg.textContent=message;
}
// These aliases identify the two profiles. Access is independently enforced by database rules.
async function profile(user){
    const bytes=new TextEncoder().encode(user.email.trim().toLowerCase());
    const digest=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',bytes)),b=>b.toString(16).padStart(2,'0')).join('');
    return digest==='b6d01fea3729e0dc8de6a89c262e5515d94ffd715bd72883744e0d6970aa6c2a'?'1':digest==='4278b83dddbfcc59c6ffa602bc8f94d380d2d4a47b967e1d258a066dbf730cf3'?'2':'';
}
const themeKey='home-planner-dark';
function theme(dark){
    document.documentElement.classList.toggle('dark',dark);
    $('meta[name="theme-color"]').content=dark?'#10191c':'#f3f6f4';
    try{localStorage.setItem(themeKey,String(dark))}catch{}
}
let dark=matchMedia('(prefers-color-scheme: dark)').matches;
try{dark=JSON.parse(localStorage.getItem(themeKey))??dark}catch{}
theme(dark);
async function start(){
    const config=await (await fetch('./config.json',{cache:'no-store'})).json();
    const [app,authSdk,rtdb]=await Promise.all(['app','auth','database'].map(name=>import('https://www.gstatic.com/firebasejs/11.10.0/firebase-'+name+'.js')));
    const firebase=app.initializeApp(config), auth=authSdk.getAuth(firebase), db=rtdb.getDatabase(firebase);
    const home=rtdb.ref(db,'home');
    let active=false,connected=false,latest=null,listener;
    const publish=()=>listener?.(latest?.payload??'',latest?String(latest.rev):'',connected?'live':'offline');
    const logout=async()=>{await authSdk.signOut(auth);location.reload()};
    $('#exit').onclick=logout;
    globalThis.razem={
        logout, theme, dark:()=>dark,
        space(insert){
            // Physical keyboards expose keydown. iOS can send only beforeinput.
            const editable=e=>e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement || e.target.isContentEditable;
            const handle=e=>{
                if(!editable(e)||e.isComposing||!e.cancelable)return;
                if(e.type==='keydown'){
                    if(e.key!==' '||e.altKey||e.ctrlKey||e.metaKey)return;
                }else if(e.inputType!=='insertText'||![' ','\u00a0'].includes(e.data))return;
                e.preventDefault();e.stopImmediatePropagation();insert();
            };
            out.addEventListener('keydown',handle,true);
            out.addEventListener('beforeinput',handle,true);
        },
        listen(fn){listener=fn;queueMicrotask(publish)},
        async save(version,payload){
            if(!connected)return 'Brak połączenia. Poczekaj na synchronizację.';
            try{
                const result=await rtdb.runTransaction(home,update(version,payload),{applyLocally:false});
                if(!result.committed)return 'Lista zmieniła się. Wróć i sprawdź aktualne dane.';
                const value=result.snapshot.val();
                if(value.rev>latest.rev){latest=value;publish()}
                return 'ok';
            }catch{return 'Nie udało się potwierdzić zapisu. Sprawdź dane.'}
        }
    };
    form.onsubmit=async e=>{
        e.preventDefault();
        msg.textContent='Logowanie…';
        try{
            const provider=new authSdk.GoogleAuthProvider();
            provider.setCustomParameters({prompt:'select_account'});
            await authSdk.signInWithPopup(auth,provider);
        }catch(e){msg.textContent='Logowanie przerwane. Zezwól na wyskakujące okna i spróbuj ponownie. '+(e.code??'')}
    };
    authSdk.onAuthStateChanged(auth,async user=>{
        if(!user){
            if(active){location.reload();return}
            form.hidden=false;msg.textContent='Dostęp dla dwóch domowników.';return;
        }
        active=true;form.hidden=true;$('#exit').hidden=false;msg.textContent='Pobieranie danych…';
        const actor=await profile(user);
        if(!actor){error('To konto nie jest przypisane do domu.');return}
        globalThis.razem.actor=()=>actor;
        rtdb.onValue(rtdb.ref(db,'.info/connected'),s=>{connected=s.val()===true;publish()});
        rtdb.onValue(home,async snapshot=>{
            const first=latest===null;
            latest=snapshot.val()??{rev:0,payload:''};publish();
            if(first){
                try{
                    msg.textContent='Uruchamianie aplikacji…';
                    const {dotnet}=await import('./_framework/dotnet.js'+new URL(import.meta.url).search);
                    const runtime=await dotnet.create();
                    gate.hidden=true;out.hidden=false;
                    await runtime.runMain(runtime.getConfig().mainAssemblyName, []);
                }catch(e){console.error(e);error('Nie udało się wczytać aplikacji. Odśwież stronę.')}
            }
        },()=>{connected=false;publish();error('Brak dostępu do domu. Sprawdź konto i reguły bazy.')});
    });
}
start().catch(()=>error('Nie udało się połączyć. Sprawdź sieć i konfigurację Firebase.'));
