// Apoio ao uso offline: armazenamento local (fila de lançamentos e cache de categorias)
// e aviso ao app quando a conexão volta. Tudo tolera localStorage indisponível
// (modo privado, dados do site bloqueados) — nesses casos o app só perde o recurso offline.
window.gastaiArmazenamento = {
    ler: chave => {
        try { return window.localStorage.getItem(chave); } catch { return null; }
    },
    gravar: (chave, valor) => {
        try { window.localStorage.setItem(chave, valor); return true; } catch { return false; }
    },
    remover: chave => {
        try { window.localStorage.removeItem(chave); } catch { /* sem efeito */ }
    }
};

window.gastaiConexao = {
    _ouvinte: null,

    registrar: referencia => {
        window.gastaiConexao.cancelar();
        window.gastaiConexao._ouvinte = () => referencia.invokeMethodAsync('AoVoltarOnline');
        window.addEventListener('online', window.gastaiConexao._ouvinte);
    },

    cancelar: () => {
        if (window.gastaiConexao._ouvinte) {
            window.removeEventListener('online', window.gastaiConexao._ouvinte);
            window.gastaiConexao._ouvinte = null;
        }
    }
};
