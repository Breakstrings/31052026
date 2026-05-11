// BIM-BOT Hub - Logic
declare const signalR: any;

const levelForm = document.getElementById('level-form') as HTMLFormElement;
const gridForm = document.getElementById('grid-form') as HTMLFormElement;
const logsContainer = document.getElementById('sync-logs') as HTMLElement;
const revitLogs = document.getElementById('revit-progress') as HTMLElement;
const btnMonitor = document.getElementById('btn-connect-monitor') as HTMLButtonElement;
const btnSyncAll = document.getElementById('btn-sync-all') as HTMLButtonElement;
const statusBox = document.getElementById('monitor-status') as HTMLElement;

// --- IMPORTACIÓN ---
const fileInput = document.getElementById('file-import') as HTMLInputElement;
const btnUploadTrigger = document.getElementById('btn-upload-trigger') as HTMLButtonElement;
const btnProcessImport = document.getElementById('btn-process-import') as HTMLButtonElement;
const fileNameDisplay = document.getElementById('file-name-display') as HTMLElement;

function addDBLog(message: string, type: 'info' | 'success' | 'error' = 'info') {
    const entry = document.createElement('div');
    entry.className = `log-entry ${type}`;
    entry.textContent = `[${new Date().toLocaleTimeString()}] ${message}`;
    logsContainer.prepend(entry);
}

function addRevitLog(message: string, highlight: boolean = false) {
    const entry = document.createElement('div');
    entry.className = `revit-entry ${highlight ? 'highlight-log' : ''}`;
    entry.style.fontSize = "0.85rem";
    entry.style.borderBottom = "1px solid rgba(255,255,255,0.1)";
    entry.style.padding = "4px 0";
    entry.innerHTML = highlight ? `<strong>${message}</strong>` : `> ${message}`;
    revitLogs.prepend(entry);
}

// --- MONITOREO MANUAL REAVIT ---
let connection: any = null;

btnMonitor.addEventListener('click', async () => {
    if (connection) return;
    btnMonitor.textContent = "Conectando...";
    connection = new signalR.HubConnectionBuilder()
        .withUrl("http://localhost:5000/progress")
        .withAutomaticReconnect()
        .build();

    connection.on("LevelProgress", (created: number, total: number, name: string) => {
        addRevitLog(`Nivel ${name} creado correctamente (${created}/${total})`, true);
    });

    connection.on("GridProgress", (created: number, total: number, name: string, origin: string, dest: string) => {
        addRevitLog(`Grilla ${name} [${origin} → ${dest}] creada (${created}/${total})`);
    });

    try {
        await connection.start();
        statusBox.textContent = "Estado: Conectado a Revit";
        statusBox.className = "status-box online";
        btnMonitor.style.display = "none";
        addRevitLog("📡 Monitor Real-Time activado.", true);
    } catch (err) {
        statusBox.textContent = "Estado: Revit no disponible (5000)";
        statusBox.className = "status-box offline";
        btnMonitor.textContent = "Reintentar Conexión";
        connection = null;
    }
});

// --- LÓGICA DE IMPORTACIÓN ---
btnUploadTrigger.addEventListener('click', () => fileInput.click());

fileInput.addEventListener('change', () => {
    if (fileInput.files && fileInput.files.length > 0) {
        fileNameDisplay.textContent = fileInput.files[0].name;
        btnProcessImport.disabled = false;
    }
});

btnProcessImport.addEventListener('click', async () => {
    if (!fileInput.files || fileInput.files.length === 0) return;
    
    const file = fileInput.files[0];
    const reader = new FileReader();
    
    btnProcessImport.disabled = true;
    btnProcessImport.textContent = "Procesando...";

    reader.onload = async (e) => {
        try {
            const rawContent = e.target?.result as string;
            let jsonContent = rawContent;
            if (file.name.endsWith('.md')) {
                const match = rawContent.match(/\{[\s\S]*\}/);
                if (match) jsonContent = match[0];
            }
            
            const data = JSON.parse(jsonContent);
            addDBLog(`📂 Inyectando proyecto: ${data.levels?.length || 0} Niveles, ${data.grids?.length || 0} Grillas.`);

            if (data.levels) {
                const response = await fetch('http://127.0.0.1:8665/api/batch/levels', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ levels: data.levels })
                });
                const res = await response.json();
                addDBLog(`✅ Niveles: ${res.processed} procesados.`, "success");
            }

            if (data.grids) {
                const response = await fetch('http://127.0.0.1:8665/api/batch/grids', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ grids: data.grids })
                });
                const res = await response.json();
                addDBLog(`✅ Grillas: ${res.processed} procesadas.`, "success");
            }

            addDBLog("✨ Importación GABIM finalizada.", "success");
        } catch (error: any) {
            addDBLog(`❌ Error: ${error.message}`, "error");
        } finally {
            btnProcessImport.disabled = false;
            btnProcessImport.textContent = "Inyectar en BIM-BOT";
        }
    };
    reader.readAsText(file);
});

// --- ORQUESTACIÓN GLOBAL (Sync All) ---
btnSyncAll.addEventListener('click', async () => {
    btnSyncAll.disabled = true;
    btnSyncAll.textContent = "⚙️ Orquestando...";
    addDBLog("🚀 Iniciando sincronización global...");

    try {
        const response = await fetch('http://127.0.0.1:8665/api/galaxy/datum');
        const datum = await response.json();
        
        if (datum.niveles.length > 0) {
            await fetch('http://127.0.0.1:8665/api/batch/levels', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ levels: datum.niveles })
            });
        }

        if (datum.ejes.length > 0) {
            await fetch('http://127.0.0.1:8665/api/batch/grids', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ grids: datum.ejes })
            });
        }

        addDBLog("✨ Modelo Revit actualizado desde DB.", "success");
    } catch (error: any) {
        addDBLog(`❌ Error: ${error.message}`, "error");
    } finally {
        btnSyncAll.disabled = false;
        btnSyncAll.textContent = "Construir Proyecto en Revit";
    }
});

// --- FORMULARIOS INDIVIDUALES ---
levelForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        nombre_nivel: (document.getElementById('level-name') as HTMLInputElement).value,
        elevacion_base_m: parseFloat((document.getElementById('level-elev') as HTMLInputElement).value) || 0,
        altura_entrepiso_m: parseFloat((document.getElementById('level-height') as HTMLInputElement).value) || 0,
        tipo_nivel: "Estructural"
    };
    addDBLog(`Enviando ${data.nombre_nivel} a BIM-BOT DB...`);
    try {
        await fetch('http://127.0.0.1:8665/api/batch/levels', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ levels: [data] })
        });
        addDBLog(`✅ ÉXITO: ${data.nombre_nivel} guardado.`, 'success');
        levelForm.reset();
    } catch (error: any) {
        addDBLog(`❌ ERROR: ${error.message}`, 'error');
    }
});

gridForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        name: (document.getElementById('grid-name') as HTMLInputElement).value,
        start_x_m: 0, start_y_m: 0, end_x_m: 10, end_y_m: 0,
        nombre_nivel: "NIV-01",
        origen: (document.getElementById('grid-origin') as HTMLInputElement).value,
        destino: (document.getElementById('grid-dest') as HTMLInputElement).value
    };
    try {
        await fetch('http://127.0.0.1:8665/api/batch/grids', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ grids: [data] })
        });
        addDBLog(`✅ ÉXITO: Eje ${data.name} guardado.`, 'success');
        gridForm.reset();
    } catch (error: any) {
        addDBLog(`❌ ERROR: ${error.message}`, 'error');
    }
});
