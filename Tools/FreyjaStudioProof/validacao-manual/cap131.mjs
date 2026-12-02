import { api } from "./lib.mjs";
const ID="00d01a44-e3a4-4ae1-804e-c5349822e788"; const a=(await api("GET","/api/actions/"+ID)).json;
const cat=(await api("GET","/api/source-catalog")).json; console.log("geração ação",a.catalogGenerationId.slice(0,8),"catálogo",cat.generationId.slice(0,8));
const cap=await api("POST",`/api/actions/${ID}/capture`,{revision:a.revision,timeSeconds:1.2,cameraPreset:"context",width:640,height:480,iterationLimit:2}); console.log("capturar",cap.status,JSON.stringify(cap.json).slice(0,160));
