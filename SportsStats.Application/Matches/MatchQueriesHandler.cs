using SportsStats.Application.Matches.DTOs.Responses;
using SportsStats.Application.Players;
using SportsStats.Application.Teams;
using SportsStats.Application.Tournaments.DTOs.Shared;
using SportsStats.Application.Tournaments.Mappers;
using SportsStats.Application.Tournaments.Mappers.Rules;
using SportsStats.Domain.Matches;
using SportsStats.Domain.Teams;
using SportsStats.Domain.Tournaments;
using System;
using System.Collections.Generic;
using System.Text;

namespace SportsStats.Application.Matches
{
	public class MatchQueriesHandler(
		IMatchRepository matchRepository,
		ITeamRepository teamRepository,
		ITournamentRepository tournamentRepository,
		TeamApplicationService teamApplicationService,
		PlayerApplicationService playerApplicationService)
	{
		private readonly IMatchRepository _matchRepository = matchRepository;
		private readonly ITeamRepository _teamRepository = teamRepository;
		private readonly ITournamentRepository _tournamentRepository = tournamentRepository;
		private readonly TeamApplicationService _teamApplicationService = teamApplicationService;
		private readonly PlayerApplicationService _playerApplicationService = playerApplicationService;


		public async Task<MatchDTO> GetByIdAsync(int matchId)
		{
			Match match = await _matchRepository.GetByIdAsync(matchId);

			var homeTeam = await _teamApplicationService.GetByIdAsync(match.HomeTeam.Id);
			var awayTeam = await _teamApplicationService.GetByIdAsync(match.AwayTeam.Id);
			var tournament = await _tournamentRepository.GetByIdAsync(match.TournamentId);
			var homeTeamRoster = await _playerApplicationService.GetByIdAsync(match.HomeTeam.Roster.ToList());
			var awayTeamRoster = await _playerApplicationService.GetByIdAsync(match.AwayTeam.Roster.ToList());
			return MatchMapper.ToDTO(match, homeTeam, awayTeam, homeTeamRoster, awayTeamRoster, TournamentMapper.ToDTO(tournament));
		}
		public async Task<List<MatchShortDTO>> GetFinishedByTournamentAsync(int tournamentId, int page, int pageSize)
		{
			List<Match> matches = await _matchRepository.GetFinishedByTournamentAsync(tournamentId, page, pageSize);
			return await GetMatchDTOsByMatchesAsync(matches);
		}
		public async Task<List<MatchShortDTO>> GetScheduleByTournamentAsync(int tournamentId, int page, int pageSize)
		{
			List<Match> matches = await _matchRepository.GetScheduleByTournamentAsync(tournamentId, page, pageSize);
			return await GetMatchDTOsByMatchesAsync(matches);
		}
		public async Task<List<MatchShortDTO>> GetByDateAsync(DateOnly date, int? tournamentId = null)
		{
			var matches = await _matchRepository.GetByDateAsync(date, tournamentId);
			return await GetMatchDTOsByMatchesAsync(matches);
		}
		public async Task<List<MatchShortDTO>> GetFinishedByTeamAsync(int teamId, int page, int pageSize)
		{
			var matches = await _matchRepository.GetFinishedByTeamAsync(teamId, page, pageSize);
			return await GetMatchDTOsByMatchesAsync(matches);
		}
		public async Task<List<MatchShortDTO>> GetScheduleByTeamAsync(int teamId, int page, int pageSize)
		{
			var matches = await _matchRepository.GetScheduleByTeamAsync(teamId, page, pageSize);
			return await GetMatchDTOsByMatchesAsync(matches);
		}
		private async Task<List<MatchShortDTO>> GetMatchDTOsByMatchesAsync(List<Match> matches)
		{
			var teamIds = matches.SelectMany(m => new[] { m.HomeTeam.Id, m.AwayTeam.Id }).ToList();
			var teams = await _teamRepository.GetByIdAsync(teamIds);
			var teamsDTO = teams.Select(TeamMapper.ToDTO).ToDictionary(t => t.Id);

			return matches.Select(m => MatchMapper.ToDTO(m, teamsDTO[m.HomeTeam.Id], teamsDTO[m.AwayTeam.Id])).ToList();
		}

		public async Task<bool> IsFinished(int matchId)
		{
			var match = await _matchRepository.GetByIdAsync(matchId);
			return match.IsMatchFinished();
		}
		public async Task<MatchShortDTO> GetShortByIdAsync(int matchId)
		{
			var match = await _matchRepository.GetByIdAsync(matchId);
			List<int> teamIds = [match.HomeTeam.Id, match.AwayTeam.Id];
			var teams = await _teamRepository.GetByIdAsync(teamIds);
			var teamsDTO = teams.Select(TeamMapper.ToDTO).ToDictionary(t => t.Id);
			return MatchMapper.ToDTO(match, teamsDTO[match.HomeTeam.Id], teamsDTO[match.AwayTeam.Id]);
		}
		public async Task<TournamentRulesDTO> GetRulesByIdAsync(int matchId)
		{
			return MatchRulesMapper.ToDTO(await _matchRepository.GetRulesByIdAsync(matchId));
		}
	}
}
