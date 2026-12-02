import { api, sleep } from "./lib.mjs";
let r=await api("GET","/api/source-folders"); console.log("GET",r.status,JSON.stringify(r.json).slice(0,400));
const list=[
 {path:"Assets/_Project/Art/Animations/Tools",enabled:true,label:"Projeto · Tools"},
 {path:"Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE",enabled:true,label:"Kevin Iglesias · Basic Motions"},
 {path:"Assets/Kevin Iglesias/Human Animations",enabled:true,label:"Kevin Iglesias · Human Animations"},
 {path:"Assets/ThirdParty/Quaternius/Universal Animation Library",enabled:true,label:"Quaternius · Universal Animation Library"}];
r=await api("PUT","/api/source-folders/animations",{animationFolders:list}); console.log("PUT",r.status,JSON.stringify(r.json).slice(0,300));
const c=(await api("GET","/api/source-catalog")).json; const an=c.items.filter(i=>i.type==="animation");
const by={}; for(const i of an){const k=(i.package||"?")+" / "+(i.state||i.status); by[k]=(by[k]||0)+1;} console.log("animações",an.length, JSON.stringify(by));
