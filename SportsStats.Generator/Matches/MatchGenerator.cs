using SportsStats.Application.Matches;
using SportsStats.Application.Players;
using System;
using System.Collections.Generic;
using System.Text;

namespace ConsoleApp.Matches
{
	public class MatchGenerator(
		MatchLifecycleService matchLifecycleService,
		MatchRosterService matchRosterService,
		MatchQueriesHandler matchQueriesHandler,
		PlayerApplicationService playerApplicationService,
		GoalsGenerator goalsGenerator)
	{
		private readonly MatchLifecycleService _matchLifecycleService = matchLifecycleService;
		private readonly MatchRosterService _matchRosterService = matchRosterService;
		private readonly MatchQueriesHandler _matchQueriesHandler = matchQueriesHandler;
		private readonly PlayerApplicationService _playerApplicationService = playerApplicationService;
		private readonly GoalsGenerator _goalsGenerator = goalsGenerator;

		public async Task<int> GenerateMatchAsync(int homeTeamId, int awayTeamId, int tournamentId, DateTime scheduleAt)
		{
			int matchId = await _matchLifecycleService.CreateAsync(tournamentId, homeTeamId, awayTeamId, scheduleAt);

			await GenerateMatchRosterAsync(matchId, homeTeamId, awayTeamId);
			await _matchLifecycleService.StartAsync(matchId);

			bool matchIsFinished = await _matchQueriesHandler.IsFinished(matchId);
			int period = 0;
			while (!matchIsFinished)
			{
				if (period != 0)
					await _matchLifecycleService.StartPeriodAsync(matchId);
				await _goalsGenerator.GenerateGoalsAsync(matchId, period);
				matchIsFinished = await _matchQueriesHandler.IsFinished(matchId);
				if (!matchIsFinished)
					await _matchLifecycleService.FinishPeriodAsync(matchId);
				matchIsFinished = await _matchQueriesHandler.IsFinished(matchId);
				period++;
			}

			return matchId;
		}
		public async Task GenerateMatchRosterAsync(int matchId, int homeTeamId, int awayTeamId)
		{
			var homeTeamPlayers = await _playerApplicationService.GetByteamAsync(homeTeamId);
			var awayTeamPlayers = await _playerApplicationService.GetByteamAsync(awayTeamId);

			var homeTeamPlayerIds = homeTeamPlayers.Select(p => p.Id).ToList();
			var awayTeamPlayerIds = awayTeamPlayers.Select(p => p.Id).ToList();

			await _matchRosterService.SetPlayersToRosterAsync(matchId, homeTeamPlayerIds, homeTeamId);
			await _matchRosterService.SetPlayersToRosterAsync(matchId, awayTeamPlayerIds, awayTeamId);
		}
		public async Task<int> CreateMatchAsync(int homeTeamId, int awayTeamId, int tournamentId, DateTime scheduleAt)
		{
			int matchId = await _matchLifecycleService.CreateAsync(tournamentId, homeTeamId, awayTeamId, scheduleAt);
			return matchId;
		}
	}
}
