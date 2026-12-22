using System.Text.Encodings.Web;
using System.Text.Json;
using backend.Models;
using Microsoft.AspNetCore.Identity;

namespace backend.Data;

public static class DbSeeder
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void Seed(AppDbContext db)
    {
        if (db.Usuarios.Any(u => u.Email == "marina@exemplo.com"))
            return;

        var hoje = DateTime.UtcNow.Date;
        var hasher = new PasswordHasher<Usuario>();

        var marina = new Usuario
        {
            Nome = "Marina Costa",
            Email = "marina@exemplo.com",
            MetaDiariaCartoes = 20,
            Tema = "claro",
            CriadoEm = hoje.AddDays(-10)
        };
        marina.SenhaHash = hasher.HashPassword(marina, "estudar123");

        db.Usuarios.Add(marina);
        db.SaveChanges();

        var dDirAdm = new Disciplina { UsuarioId = marina.Id, Nome = "Direito Administrativo", CorHex = "#4A7C68", CriadoEm = hoje.AddDays(-8) };
        var dArqSoft = new Disciplina { UsuarioId = marina.Id, Nome = "Arquitetura de Software", CorHex = "#5282A6", CriadoEm = hoje.AddDays(-7) };
        var dIngles = new Disciplina { UsuarioId = marina.Id, Nome = "Inglês", CorHex = "#A67D52", CriadoEm = hoje.AddDays(-6) };

        db.Disciplinas.AddRange(dDirAdm, dArqSoft, dIngles);
        db.SaveChanges();

        var mDirAdm = new Material
        {
            UsuarioId = marina.Id,
            DisciplinaId = dDirAdm.Id,
            Titulo = "Princípios da Administração Pública",
            TipoOrigem = "texto",
            ConteudoOriginal = "Os princípios expressos na Constituição (LIMPE) orientam a atuação da administração pública: Legalidade, Impessoalidade, Moralidade, Publicidade e Eficiência.",
            ResumoEstruturado = "## Visão geral\nOs princípios constitucionais expressos da Administração Pública formam o acrônimo **LIMPE** (art. 37, caput, da CF/88).\n\n- **Legalidade:** só pode fazer o que a lei autoriza ou determina.\n- **Impessoalidade:** busca do interesse público, sem privilégios ou promoção pessoal.\n- **Moralidade:** atuação ética, honesta e de boa-fé.\n- **Publicidade:** transparência dos atos, salvo sigilo legal.\n- **Eficiência:** melhor resultado possível com uso racional de recursos.",
            NivelDetalhe = "equilibrado",
            Status = "pronto",
            CriadoEm = hoje
        };

        var mArqSoft = new Material
        {
            UsuarioId = marina.Id,
            DisciplinaId = dArqSoft.Id,
            Titulo = "Padrões de projeto: visão geral",
            TipoOrigem = "texto",
            ConteudoOriginal = "Padrões criacionais, estruturais e comportamentais ajudam a resolver problemas recorrentes de design de software orientado a objetos.",
            ResumoEstruturado = "## Visão geral\nOs padrões de projeto (GoF) são soluções reutilizáveis divididas em três famílias:\n\n- **Criacionais:** controlam como objetos são criados (ex.: Singleton, Factory Method).\n- **Estruturais:** organizam a composição de classes e objetos (ex.: Adapter, Facade, Decorator).\n- **Comportamentais:** definem comunicação e responsabilidades (ex.: Observer, Strategy).",
            NivelDetalhe = "equilibrado",
            Status = "pronto",
            CriadoEm = hoje.AddDays(-1)
        };

        var mIngles = new Material
        {
            UsuarioId = marina.Id,
            DisciplinaId = dIngles.Id,
            Titulo = "Present perfect na prática",
            TipoOrigem = "texto",
            ConteudoOriginal = "O Present Perfect (have/has + past participle) conecta ações passadas ao presente, expressando experiências, resultados atuais ou continuidade.",
            ResumoEstruturado = "## Visão geral\nFormado por **have/has + past participle**, o Present Perfect liga o passado ao momento atual.\n\n- **Experiências sem data exata:** *I have visited Lisbon.*\n- **Ações recentes com efeito no presente:** *She has finished the report.*\n- **Continuidade:** use **since** (ponto de início) e **for** (duração).",
            NivelDetalhe = "equilibrado",
            Status = "pronto",
            CriadoEm = hoje.AddDays(-2)
        };

        db.Materiais.AddRange(mDirAdm, mArqSoft, mIngles);
        db.SaveChanges();

        var cartoes = new List<Cartao>
        {
            // ===== Direito Administrativo: 10 (8 pendentes hoje, 2 dominados futuros) =====
            CriarCartao(mDirAdm.Id, "Como você explicaria “Legalidade”?",
                ["A administração pública só pode agir conforme autorizado pela lei.",
                 "A atuação administrativa deve buscar o interesse público, sem favorecimentos pessoais.",
                 "Os agentes públicos devem atuar com ética, boa-fé e honestidade.",
                 "Os atos administrativos devem ser transparentes, ressalvadas as hipóteses de sigilo previstas em lei."],
                0, "Na esfera pública, a legalidade é estrita: o administrador só faz o que a lei autoriza ou determina.", "aprendizagem", 1, 1, 2.5, hoje.AddHours(-2)),
            CriarCartao(mDirAdm.Id, "Qual princípio proíbe a promoção pessoal de autoridades em publicidade oficial?",
                ["Eficiência", "Impessoalidade", "Legalidade", "Autotutela"],
                1, "A impessoalidade exige que os atos sejam atribuídos ao órgão, não à pessoa do agente público.", "aprendizagem", 1, 1, 2.5, hoje.AddHours(-1)),
            CriarCartao(mDirAdm.Id, "Agir com ética, probidade e boa-fé na gestão pública reflete o princípio da:",
                ["Publicidade", "Supremacia", "Moralidade", "Especialidade"],
                2, "A moralidade administrativa impõe padrões éticos além da simples letra da lei.", "novo", 0, 0, 2.5, hoje.AddHours(-1)),
            CriarCartao(mDirAdm.Id, "Qual exceção é admitida ao princípio da Publicidade?",
                ["Decisões sobre licitações comuns", "Sigilo imprescindível à segurança ou intimidade", "Salários de servidores efetivos", "Vontade do gestor local"],
                1, "A transparência é a regra, sendo o sigilo restrito às hipóteses legais.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mDirAdm.Id, "O princípio da Eficiência foi incluído expressamente no art. 37 por qual objetivo?",
                ["Aumentar o sigilo dos atos", "Reduzir o número de concursos", "Exigir qualidade, presteza e economicidade no serviço público", "Permitir decisões sem previsão legal"],
                2, "Inserida pela EC 19/1998, a eficiência orienta a entregar melhores resultados com menos desperdício.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mDirAdm.Id, "O poder de rever os próprios atos, anulando os ilegais e revogando os inconvenientes, chama-se:",
                ["Hierarquia", "Autotutela", "Razoabilidade", "Continuidade"],
                1, "A autotutela permite à administração corrigir atos ilegais ou inoportunos sem depender do Judiciário.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mDirAdm.Id, "Entre o interesse público e o interesse privado, qual princípio orienta a ponderação da administração?",
                ["Supremacia do interesse público", "Publicidade irrestrita", "Informalismo", "Isonomia tributária"],
                0, "Em conflito legítimo, o interesse coletivo prevalece sobre o individual, respeitando os direitos fundamentais.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mDirAdm.Id, "A regra de não interromper serviços essenciais como saúde e energia expressa o princípio da:",
                ["Motivação", "Continuidade dos serviços públicos", "Segurança jurídica", "Especialidade"],
                1, "Serviços públicos essenciais atendem necessidades coletivas permanentes e não podem parar sem motivo legal.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mDirAdm.Id, "Qual conjunto reúne corretamente os 5 princípios do acrônimo LIMPE?",
                ["Liberdade, Impessoalidade, Moralidade, Proporcionalidade e Equidade",
                 "Legalidade, Impessoalidade, Moralidade, Publicidade e Eficiência",
                 "Legalidade, Isonomia, Motivação, Publicidade e Economia",
                 "Licitação, Impessoalidade, Moralidade, Presteza e Eficiência"],
                1, "LIMPE reúne Legalidade, Impessoalidade, Moralidade, Publicidade e Eficiência.", "dominado", 3, 6, 2.6, hoje.AddDays(3)),
            CriarCartao(mDirAdm.Id, "A obrigação de indicar os fundamentos de fato e de direito de um ato administrativo refere-se à:",
                ["Motivação", "Publicidade", "Hierarquia", "Sindicância"],
                0, "A motivação permite o controle de legalidade e impede decisões arbitrárias.", "dominado", 3, 7, 2.6, hoje.AddDays(4)),

            // ===== Arquitetura de Software: 8 (6 pendentes hoje, 2 futuros) =====
            CriarCartao(mArqSoft.Id, "Qual padrão garante apenas uma instância de uma classe e oferece acesso global a ela?",
                ["Factory Method", "Observer", "Singleton", "Adapter"],
                2, "O Singleton centraliza a criação para manter somente uma instância ativa.", "aprendizagem", 1, 1, 2.5, hoje.AddHours(-2)),
            CriarCartao(mArqSoft.Id, "Para integrar duas interfaces incompatíveis sem alterar o código original, usa-se o padrão:",
                ["Strategy", "Adapter", "Builder", "Template Method"],
                1, "O Adapter funciona como um conversor entre a interface esperada e a interface existente.", "novo", 0, 0, 2.5, hoje.AddHours(-1)),
            CriarCartao(mArqSoft.Id, "Qual categoria agrupa padrões como Strategy e Observer?",
                ["Criacionais", "Estruturais", "Comportamentais", "Persistenciais"],
                2, "Padrões comportamentais tratam da comunicação e distribuição de responsabilidades entre objetos.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mArqSoft.Id, "No padrão Observer, o que acontece quando o estado do sujeito (Subject) muda?",
                ["A aplicação é reiniciada", "Todos os observadores inscritos são notificados automaticamente", "O objeto anterior é serializado", "Uma única instância é criada"],
                1, "O Observer desacopla o emissor dos interessados via inscrição e notificação.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mArqSoft.Id, "Qual padrão permite trocar algoritmos em tempo de execução sem vários if/else?",
                ["Strategy", "Facade", "Singleton", "Proxy"],
                0, "Strategy encapsula cada algoritmo em uma classe com a mesma interface.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mArqSoft.Id, "Uma interface simplificada na frente de um subsistema complexo descreve o padrão:",
                ["Decorator", "Composite", "Facade", "Prototype"],
                2, "O Facade reduz a complexidade aparente oferecendo um ponto único e simples de uso.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mArqSoft.Id, "Qual padrão adiciona novas responsabilidades a um objeto dinamicamente sem usar herança?",
                ["Factory", "Decorator", "Command", "Iterator"],
                1, "Decorator envolve o objeto original adicionando comportamento em camadas flexíveis.", "aprendizagem", 2, 4, 2.5, hoje.AddDays(4)),
            CriarCartao(mArqSoft.Id, "Delegar a escolha da subclasse a ser instanciada para subclasses ou métodos fábrica é a ideia do:",
                ["Factory Method", "Observer", "Mediator", "Flyweight"],
                0, "O Factory Method desacopla quem consome o objeto da lógica concreta de instanciação.", "dominado", 3, 8, 2.6, hoje.AddDays(5)),

            // ===== Inglês: 6 (3 pendentes hoje, 3 futuros) =====
            CriarCartao(mIngles.Id, "Qual frase usa corretamente o Present Perfect?",
                ["She have finished the book.", "She has finished the book.", "She finished have the book.", "She is finished the book yesterday."],
                1, "Com he, she e it usamos 'has' + particípio passado.", "aprendizagem", 1, 1, 2.5, hoje.AddHours(-1)),
            CriarCartao(mIngles.Id, "Quando usamos 'since' no Present Perfect?",
                ["Para indicar a duração total (ex.: two hours)", "Para indicar um ponto específico de início (ex.: 2022)", "Apenas em perguntas negativas", "Apenas com verbos irregulares"],
                1, "'Since' marca o ponto de partida; 'for' marca o período de duração.", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mIngles.Id, "Qual é a forma correta para expressar uma experiência de vida sem data definida?",
                ["I have visited Tokyo twice.", "I have visit Tokyo last year.", "I am visited Tokyo twice.", "I did have visit Tokyo."],
                0, "Experiências sem data fechada pedem Present Perfect (have/has + past participle).", "novo", 0, 0, 2.5, hoje),
            CriarCartao(mIngles.Id, "Complete corretamente: 'We have lived in Brasília ___ three years.'",
                ["since", "ago", "for", "from"],
                2, "'Three years' é uma duração, então usamos 'for'.", "aprendizagem", 2, 6, 2.5, hoje.AddDays(6)),
            CriarCartao(mIngles.Id, "Qual advérbio costuma aparecer em perguntas no sentido de 'já' ou 'alguma vez'?",
                ["ever", "yesterday", "ago", "tomorrow"],
                0, "Ex.: 'Have you ever tried sushi?' usa 'ever' para perguntar sobre experiências.", "aprendizagem", 2, 7, 2.5, hoje.AddDays(7)),
            CriarCartao(mIngles.Id, "Em 'He has just arrived', o termo 'just' indica que a ação:",
                ["Nunca aconteceu", "Aconteceu há muito tempo", "Acabou de acontecer", "Vai acontecer amanhã"],
                2, "'Just' no Present Perfect expressa uma ação muito recente.", "dominado", 3, 10, 2.7, hoje.AddDays(8))
        };

        db.Cartoes.AddRange(cartoes);
        db.SaveChanges();

        // Histórico dos últimos 5 dias seguidos (totalizando 49 revisões, sendo 7 hoje)
        var revisoesPorDia = new (int DiasAtras, int Quantidade)[]
        {
            (0, 7),
            (1, 14),
            (2, 10),
            (3, 12),
            (4, 6)
        };

        var idx = 0;
        foreach (var (diasAtras, qtd) in revisoesPorDia)
        {
            var dataBase = hoje.AddDays(-diasAtras).AddHours(14);
            for (var i = 0; i < qtd; i++)
            {
                var cartao = cartoes[idx % cartoes.Count];
                var acertou = i % 5 != 0;
                db.RegistrosRevisao.Add(new RegistroRevisao
                {
                    UsuarioId = marina.Id,
                    CartaoId = cartao.Id,
                    Qualidade = acertou ? 3 : 1,
                    Acertou = acertou,
                    RevisadoEm = dataBase.AddMinutes(i * 2)
                });
                idx++;
            }
        }

        // Tentativas de quiz (média ~84%)
        db.TentativasQuiz.AddRange(
            new TentativaQuiz { UsuarioId = marina.Id, MaterialId = mDirAdm.Id, TotalQuestoes = 5, Acertos = 4, RealizadoEm = hoje.AddDays(-1) },
            new TentativaQuiz { UsuarioId = marina.Id, MaterialId = mArqSoft.Id, TotalQuestoes = 20, Acertos = 17, RealizadoEm = hoje.AddDays(-2) },
            new TentativaQuiz { UsuarioId = marina.Id, MaterialId = mIngles.Id, TotalQuestoes = 8, Acertos = 7, RealizadoEm = hoje.AddDays(-3) }
        );

        db.SaveChanges();
    }

    private static Cartao CriarCartao(
        int materialId,
        string enunciado,
        string[] alternativas,
        int indiceCorreto,
        string explicacao,
        string status,
        int repeticoes,
        int intervaloDias,
        double fatorFacilidade,
        DateTime proximaRevisaoEm)
    {
        return new Cartao
        {
            MaterialId = materialId,
            Enunciado = enunciado,
            AlternativasJson = JsonSerializer.Serialize(alternativas, JsonOpts),
            IndiceCorreto = indiceCorreto,
            Explicacao = explicacao,
            Status = status,
            Repeticoes = repeticoes,
            IntervaloDias = intervaloDias,
            FatorFacilidade = fatorFacilidade,
            ProximaRevisaoEm = proximaRevisaoEm
        };
    }
}
