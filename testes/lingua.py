"""Confere a tradução: todo "texto".Tr() tem inglês, e nenhum texto do dicionário aparece no código sem passar por Tr()."""
import glob, re, sys
sys.stdout.reconfigure(encoding='utf-8'); ruim = 0
LIT = r'"((?:[^"\\]|\\.)*)"'
en = set(re.findall(r'\[' + LIT + r'\] = "', open('src/Lingua.cs', encoding='utf-8-sig').read()))
# Traduzidos onde são usados, não onde nascem.
FORA = re.compile(r'Registro\.(Nota|Erro)|Tentar\("|readonly (Tema|Letra|\(string id, string nome\))\[\]|^\s*new\("|Passo\("|Regex\.|AppRef N\(|, N\("|\bis (not )?\(?"')
NOMES = {'Brasília', 'Português'}; IDS = {'agora'}  # também é o nome da página
for p in glob.glob('src/**/*.cs', recursive=True):
    if p.endswith(('Lingua.cs', 'Testes.cs')): continue
    for i, l in enumerate(open(p, encoding='utf-8-sig'), 1):
        if l.strip().startswith('//'): continue
        for m in re.finditer(LIT, l):
            s, tr = m[1], l[m.end():].startswith('.Tr(')
            falta = tr and s not in en or not tr and s in en and s not in IDS and not FORA.search(l) or not tr and re.search(r'[à-ú]', s, re.I) and not FORA.search(l) and s not in en
            if falta and s not in NOMES: ruim += 1; print(f'{p}:{i}: {"sem inglês" if tr else "sem Tr()"}: {s}')
print('tradução: tudo certo' if not ruim else f'{ruim} para ver'); sys.exit(bool(ruim))
