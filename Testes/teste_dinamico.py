# -*- coding: utf-8 -*-
"""
Execução automatizada dos casos de teste da tela de cadastro de produtos
(equivalente: FormProduto -> EstoqueForm) do PetLimeira.

CT01..CT06 conforme o plano de teste. Grava resultados em Testes/resultados_CT.json
e imprime o passo a passo. Usa cliques brutos (win32) no menu para não bloquear
a thread de UI do WinForms.
"""
import json, os, subprocess, time
import win32api, win32con
import win32gui
from pywinauto import Application, Desktop
from pywinauto.keyboard import send_keys
from pywinauto.uia_element_info import UIAElementInfo
from pywinauto.controls.uiawrapper import UIAWrapper

MYSQL = r"C:\wamp64\bin\mysql\mysql8.4.7\bin\mysql.exe"
AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, "resultados_CT.json")
RESULTADOS = []

def salvar_resultados():
    with open(SAIDA, "w", encoding="utf-8") as f:
        json.dump(RESULTADOS, f, ensure_ascii=False, indent=2)

def log(*a):
    print(*a, flush=True)

def db(sql):
    r = subprocess.run(
        [MYSQL, "--default-character-set=utf8mb4", "-h", "127.0.0.1", "-P", "3307",
         "-uroot", "petlimeira", "-N", "-e", sql],
        capture_output=True)
    return r.stdout.decode("utf-8", "replace").strip()

def qtd_ativos():
    return int(db("select count(*) from produtos where ativo=1;") or 0)

def existe(nome):
    return int(db("select count(*) from produtos where ativo=1 and nome='%s';" % nome) or 0) > 0

def raw_click(x, y):
    win32api.SetCursorPos((int(x), int(y)))
    time.sleep(0.2)
    win32api.mouse_event(win32con.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0)
    time.sleep(0.06)
    win32api.mouse_event(win32con.MOUSEEVENTF_LEFTUP, 0, 0, 0, 0)
    time.sleep(0.4)

def _lparam(hwnd, x, y):
    cx, cy = win32gui.ScreenToClient(hwnd, (int(x), int(y)))
    return ((cy & 0xFFFF) << 16) | (cx & 0xFFFF)

def clicar_fundo(alvo, ponto_tela=None):
    """Clique em background (PostMessage) — não depende de a janela estar na frente."""
    hwnd = alvo.handle
    r = alvo.rectangle()
    x, y = ponto_tela if ponto_tela else r.mid_point()
    lp = _lparam(hwnd, x, y)
    win32gui.PostMessage(hwnd, win32con.WM_LBUTTONDOWN, win32con.MK_LBUTTON, lp)
    time.sleep(0.06)
    win32gui.PostMessage(hwnd, win32con.WM_LBUTTONUP, 0, lp)
    time.sleep(0.5)

# ── janelas ──────────────────────────────────────────────────────────────────
def encontrar(titulo, timeout=10):
    """Janelas modais do WinForms não aparecem na enumeração UIA do Desktop;
    localizamos por win32 (EnumWindows) e embrulhamos com UIAWrapper."""
    for _ in range(timeout * 2):
        hwnd = win32gui.FindWindow(None, titulo)
        if hwnd and win32gui.IsWindowVisible(hwnd):
            try:
                return UIAWrapper(UIAElementInfo(hwnd))
            except Exception:
                pass
        time.sleep(0.5)
    return None

# ── diálogo (MessageBox) ──────────────────────────────────────────────────────
def espera_dialogo(titulos, timeout=20):
    fim = time.time() + timeout
    while time.time() < fim:
        for t in titulos:
            hwnd = win32gui.FindWindow(None, t)
            if hwnd and win32gui.IsWindowVisible(hwnd):
                return hwnd
        time.sleep(0.25)
    return None

def texto_dialogo(dlg):
    staticos, botoes = [], []
    def cb(h, _):
        cls = win32gui.GetClassName(h)
        txt = win32gui.GetWindowText(h)
        if not txt:
            return
        (botoes if cls == "Button" else staticos).append(txt)
    try:
        win32gui.EnumChildWindows(dlg, cb, None)
    except Exception as e:
        return "<erro de leitura: %s>" % e
    texto_dialogo.botoes = botoes
    return " ".join(s.strip() for s in staticos if s.strip())

def clicar_botao_dialogo(dlg, botao):
    alvo = None
    def cb(h, _):
        nonlocal alvo
        # rótulos nativos vêm com omnemonico ("&Sim"); ignoramos o "&"
        if win32gui.GetClassName(h) == "Button" and \
           win32gui.GetWindowText(h).replace("&", "") == botao:
            alvo = h
    try:
        win32gui.EnumChildWindows(dlg, cb, None)
    except Exception:
        pass
    if not alvo:
        return False
    # forma canônica de um diálogo nativo: WM_COMMAND com BN_CLICKED
    ctrl_id = win32gui.GetDlgCtrlID(alvo)
    wparam = (ctrl_id & 0xFFFF) | ((win32con.BN_CLICKED & 0xFFFF) << 16)
    win32gui.PostMessage(dlg, win32con.WM_COMMAND, wparam, alvo)
    time.sleep(0.7)
    return True

def fechar_dialogo(dlg, botao="OK"):
    if not clicar_botao_dialogo(dlg, botao):
        win32gui.PostMessage(dlg, win32con.WM_KEYDOWN, win32con.VK_RETURN, 0)
        time.sleep(0.7)

# ── campos da tela ───────────────────────────────────────────────────────────
def rotulo(win, prefixo):
    for e in win.descendants(control_type="Text"):
        t = e.window_text().strip()
        if t.rstrip(": *").rstrip() == prefixo:
            return e
    raise RuntimeError("rotulo nao encontrado: %r" % prefixo)

def controle_do_campo(win, prefixo):
    lab = rotulo(win, prefixo)
    r = lab.rectangle()
    for c in win.descendants():
        if c.element_info.control_type not in ("Edit", "Spinner", "ComboBox"):
            continue
        cr = c.rectangle()
        if abs(cr.left - r.left) <= 12 and 0 <= (cr.top - r.bottom) <= 18:
            return c
    raise RuntimeError("controle nao encontrado para: %r" % prefixo)

def definir(win, prefixo, valor):
    c = controle_do_campo(win, prefixo)
    ed = c if c.element_info.control_type == "Edit" else c.descendants(control_type="Edit")[0]
    ed.set_edit_text(str(valor))
    time.sleep(0.2)

def botao(win, titulo):
    for b in win.descendants(control_type="Button"):
        if b.window_text().strip() == titulo:
            return b
    raise RuntimeError("botao nao encontrado: %r" % titulo)

def clicar_botao(win, titulo):
    clicar_fundo(botao(win, titulo))

def registrar(id_ct, regra, entrada, esperado, obtido, passou, obs=""):
    r = {"ID": id_ct, "Regra": regra, "Entrada": entrada, "Esperado": esperado,
         "Obtido": obtido, "Passou": "Sim" if passou else "NAO", "Observacao": obs}
    RESULTADOS.append(r)
    salvar_resultados()
    log("  %s -> %s | obtido: %s" % (id_ct, "PASSOU" if passou else "FALHOU", obtido[:140]))

# ═══ fluxo principal ═════════════════════════════════════════════════════════
log("== 1. Login ==")
lg = encontrar("Acesso ao Sistema", timeout=6)
if lg is None:
    log("   janela de login ausente -> sessão já ativa")
else:
    eds = lg.descendants(control_type="Edit")
    eds[0].set_edit_text("admin")
    eds[1].set_edit_text("admin")
    clicar_botao(lg, "Entrar")
    time.sleep(3)

log("== 2. Tela de Estoque ==")
est = encontrar("Estoque", timeout=6)
if est is not None:
    log("   janela Estoque já aberta:", est.rectangle())
else:
    main = Application(backend="uia").connect(title_re="PetLimeira", timeout=25)
    mw = main.top_window()
    itens = [i for i in mw.descendants(control_type="MenuItem") if i.window_text() == "Cadastro"]
    if not itens:
        raise SystemExit("menu Cadastro nao encontrado")
    r = itens[0].rectangle()
    cx = (r.left + r.right) // 2
    raw_click(cx, (r.top + r.bottom) // 2)          # abre o dropdown
    time.sleep(1.2)
    raw_click(cx, r.bottom + 56)                     # 3o item = Estoque
    time.sleep(2.5)
    est = encontrar("Estoque", timeout=8)
    if est is None:
        log("   janelas visiveis:", [w.window_text() for w in Desktop(backend="uia").windows()])
        raise SystemExit("janela Estoque nao abriu")
    log("   janela Estoque aberta:", est.rectangle())

base = qtd_ativos()
log("   produtos ativos no banco:", base)

ROT_NOME, ROT_PRECO, ROT_QTD = "Nome do produto", "Preço de venda", "Quantidade em estoque"
ROT_UNID, ROT_CUSTO, ROT_MIN = "Unidade", "Preço de custo", "Estoque mínimo"
# campos obrigatórios fora da variável em teste (preenchidos com valor válido)
EXTRAS = {ROT_UNID: "UN", ROT_CUSTO: "10", ROT_MIN: "0"}

def novo():
    clicar_botao(est, "Novo")
    time.sleep(0.6)

def status_texto():
    try:
        for t in est.descendants(control_type="Text"):
            if t.window_text().startswith("●"):
                return t.window_text()
    except Exception:
        pass
    return "?"

def executar(rotulos):
    novo()
    for rot, val in rotulos.items():
        definir(est, rot, val)
    clicar_botao(est, "Salvar Alterações")
    d = espera_dialogo(["Validação", "Salvar"])
    if d is None:
        log("   SEM DIALOGO; status da tela:", status_texto())
    return d

# ── CT01 (Regra 1: nome vazio) ───────────────────────────────────────────────
log("== CT01 ==")
d = executar({ROT_PRECO: "10", ROT_QTD: "5", **EXTRAS})
obt = texto_dialogo(d) if d else "<sem dialogo em 20s>"
registrar("CT01", "1", "Nome vazio, preco 10, qtd 5",
          "O nome é obrigatório.", obt, obt == "O nome é obrigatório.")
if d: fechar_dialogo(d)
log("   produtos ativos apos CT01:", qtd_ativos(), "(esperado: %d)" % base)

# ── CT02 (Regra 2: preco 0) ──────────────────────────────────────────────────
log("== CT02 ==")
d = executar({ROT_NOME: "Caneta", ROT_PRECO: "0", ROT_QTD: "5", **EXTRAS})
obt = texto_dialogo(d) if d else "<sem dialogo em 20s>"
registrar("CT02", "2", "Nome Caneta, preco 0, qtd 5",
          "O preço deve ser maior que zero.", obt, obt == "O preço deve ser maior que zero.")
if d: fechar_dialogo(d)
log("   produtos ativos apos CT02:", qtd_ativos(), "(esperado: %d)" % base)

# ── CT03 (Regra 2: preco negativo) ───────────────────────────────────────────
log("== CT03 ==")
d = executar({ROT_NOME: "Caneta", ROT_PRECO: "-5", ROT_QTD: "5", **EXTRAS})
obt = texto_dialogo(d) if d else "<sem dialogo em 20s>"
registrar("CT03", "2", "Nome Caneta, preco -5, qtd 5",
          "O preço deve ser maior que zero.", obt, obt == "O preço deve ser maior que zero.")
if d: fechar_dialogo(d)
log("   produtos ativos apos CT03:", qtd_ativos(), "(esperado: %d)" % base)

# ── CT04 (Regra 3: quantidade negativa) ──────────────────────────────────────
log("== CT04 ==")
d = executar({ROT_NOME: "Caneta", ROT_PRECO: "10", ROT_QTD: "-1", **EXTRAS})
obt = texto_dialogo(d) if d else "<sem dialogo em 20s>"
registrar("CT04", "3", "Nome Caneta, preco 10, qtd -1",
          "A quantidade não pode ser negativa.", obt, obt == "A quantidade não pode ser negativa.")
if d: fechar_dialogo(d)
log("   produtos ativos apos CT04:", qtd_ativos(), "(esperado: %d)" % base)

# ── CT05 (Regra 4: cadastro valido) ──────────────────────────────────────────
log("== CT05 ==")
d = executar({ROT_NOME: "Caderno", ROT_PRECO: "25,90", ROT_QTD: "10", **EXTRAS})
obt = texto_dialogo(d) if d else "<sem dialogo em 20s>"
ok_msg = obt == "Produto cadastrado com sucesso!"
if d: fechar_dialogo(d)
time.sleep(1.0)
ok_banco = existe("Caderno")
registrar("CT05", "4", "Nome Caderno, preco 25,90, qtd 10",
          'Mensagem "Produto cadastrado com sucesso!" + Caderno na lista',
          "%s | Caderno no banco: %s" % (obt, "sim" if ok_banco else "nao"),
          ok_msg and ok_banco)
log("   produtos ativos apos CT05:", qtd_ativos(), "(esperado: %d)" % (base + 1))

# ── CT06 (Regra 4: exclusao) ────────────────────────────────────────────────
log("== CT06 ==")
selecionou = False
try:
    grid = [g for g in est.descendants(control_type="DataGrid")][0]
    for e in est.descendants(control_type="DataItem"):
        if "Caderno" in e.window_text():
            clicar_fundo(grid, e.rectangle().mid_point())
            selecionou = True
            time.sleep(1.0)
            break
except Exception as ex:
    log("   erro ao ler grid:", ex)

obs = "" if selecionou else "linha ja estava selecionada apos o cadastro (CT05)"
clicar_botao(est, "Excluir")
d = espera_dialogo(["Confirmação"])
txt_conf = texto_dialogo(d) if d else "<sem dialogo de confirmacao>"
if d:
    clicar_botao_dialogo(d, "Sim")
    # a exclusão é assíncrona: aguarda a confirmação sumir e o banco mudar
    fim = time.time() + 15
    while time.time() < fim:
        ainda_aberto = win32gui.FindWindow(None, "Confirmação") != 0
        if not ainda_aberto and not existe("Caderno"):
            break
        time.sleep(0.5)

ok_fora = not existe("Caderno")
registrar("CT06", "4", "Selecionar Caderno, Excluir, responder Sim",
          "Caderno sai da lista",
          "confirmacao: %s | Caderno ainda ativo no banco: %s" % (txt_conf, "sim" if not ok_fora else "nao"),
          ok_fora, obs)

log("== RESUMO ==")
for r in RESULTADOS:
    log("  %-5s %-4s %s" % (r["ID"], r["Regra"], r["Passou"]))
log("Arquivo:", SAIDA)
