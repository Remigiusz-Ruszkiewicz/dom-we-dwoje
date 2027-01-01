import {update} from './sync.mjs';
const $=s=>document.querySelector(s), form=$('form'), msg=$('p'), out=$('#out'), gate=$('main');
function error(message){
    gate.hidden=false;out.hidden=true;msg.textContent=message;
}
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
        logout,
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
    authSdk.onAuthStateChanged(auth,user=>{
        if(!user){
            if(active){location.reload();return}
            form.hidden=false;msg.textContent='Dostęp dla dwóch domowników.';return;
        }
        active=true;form.hidden=true;$('#exit').hidden=false;msg.textContent='Pobieranie danych…';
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
